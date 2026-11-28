using CrmApi.Data;
using CrmApi.Dtos;
using CrmApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactsController : ControllerBase
{
    private readonly CrmDbContext _db;

    public ContactsController(CrmDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ContactDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? accountId,
        [FromQuery] string? externalId,
        CancellationToken ct)
    {
        var query = _db.Contacts
            .AsNoTracking()
            .Include(c => c.Account)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(externalId))
        {
            query = query.Where(c => c.ExternalId == externalId);
        }

        if (accountId.HasValue)
        {
            query = query.Where(c => c.AccountId == accountId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.FirstName.ToLower().Contains(term) ||
                c.LastName.ToLower().Contains(term) ||
                c.Email.ToLower().Contains(term) ||
                (c.JobTitle != null && c.JobTitle.ToLower().Contains(term)) ||
                (c.Account != null && c.Account.Name.ToLower().Contains(term)));
        }

        var results = await query
            .OrderByDescending(c => c.UpdatedAt)
            .ThenBy(c => c.Id)
            .Select(c => new ContactDto(
                c.Id,
                c.AccountId,
                c.Account != null ? c.Account.Name : null,
                c.FirstName,
                c.LastName,
                c.Email,
                c.Phone,
                c.JobTitle,
                c.Source,
                c.ExternalId,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(ct);

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContactDto>> GetById(int id, CancellationToken ct)
    {
        var contact = await _db.Contacts
            .AsNoTracking()
            .Include(c => c.Account)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        return contact is null ? NotFound() : Ok(ToDto(contact));
    }

    [HttpPost]
    public async Task<ActionResult<ContactDto>> Create(
        [FromBody] CreateContactRequest request,
        CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _db.Contacts.AnyAsync(c => c.Email.ToLower() == normalizedEmail, ct))
        {
            return Conflict(new { message = $"A contact with email '{request.Email}' already exists." });
        }

        if (request.AccountId.HasValue &&
            !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
        {
            return BadRequest(new { message = $"AccountId {request.AccountId.Value} does not exist." });
        }

        var now = DateTime.UtcNow;
        var contact = new Contact
        {
            AccountId = request.AccountId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone?.Trim(),
            JobTitle = request.JobTitle?.Trim(),
            Source = string.IsNullOrWhiteSpace(request.Source) ? "Manual" : request.Source.Trim(),
            ExternalId = string.IsNullOrWhiteSpace(request.ExternalId) ? null : request.ExternalId.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Contacts.Add(contact);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(contact).Reference(c => c.Account).LoadAsync(ct);
        var dto = ToDto(contact);

        return CreatedAtAction(nameof(GetById), new { id = contact.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ContactDto>> Update(
        int id,
        [FromBody] UpdateContactRequest request,
        CancellationToken ct)
    {
        var contact = await _db.Contacts.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contact is null)
        {
            return NotFound();
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var duplicateEmail = await _db.Contacts
            .AnyAsync(c => c.Id != id && c.Email.ToLower() == normalizedEmail, ct);
        if (duplicateEmail)
        {
            return Conflict(new { message = $"Another contact already uses '{request.Email}'." });
        }

        if (request.AccountId.HasValue &&
            !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
        {
            return BadRequest(new { message = $"AccountId {request.AccountId.Value} does not exist." });
        }

        contact.AccountId = request.AccountId;
        contact.FirstName = request.FirstName.Trim();
        contact.LastName = request.LastName.Trim();
        contact.Email = request.Email.Trim();
        contact.Phone = request.Phone?.Trim();
        contact.JobTitle = request.JobTitle?.Trim();
        contact.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        await _db.Entry(contact).Reference(c => c.Account).LoadAsync(ct);

        return Ok(ToDto(contact));
    }

    /// <summary>
    /// Idempotent upsert endpoint for the Connector service (matches ExternalId first, then Email).
    /// </summary>
    [HttpPost("upsert")]
    public async Task<ActionResult<ContactDto>> Upsert(
        [FromBody] CreateContactRequest request,
        CancellationToken ct)
    {
        if (request.AccountId.HasValue &&
            !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
        {
            return BadRequest(new { message = $"AccountId {request.AccountId.Value} does not exist." });
        }

        var trimmedExtId = string.IsNullOrWhiteSpace(request.ExternalId) ? null : request.ExternalId.Trim();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        Contact? contact = null;
        if (trimmedExtId is not null)
        {
            contact = await _db.Contacts.FirstOrDefaultAsync(c => c.ExternalId == trimmedExtId, ct);
        }

        contact ??= await _db.Contacts.FirstOrDefaultAsync(c => c.Email.ToLower() == normalizedEmail, ct);

        var now = DateTime.UtcNow;
        if (contact is null)
        {
            contact = new Contact
            {
                AccountId = request.AccountId,
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = request.Email.Trim(),
                Phone = request.Phone?.Trim(),
                JobTitle = request.JobTitle?.Trim(),
                Source = string.IsNullOrWhiteSpace(request.Source) ? "Connector" : request.Source.Trim(),
                ExternalId = trimmedExtId,
                CreatedAt = now,
                UpdatedAt = now
            };
            _db.Contacts.Add(contact);
        }
        else
        {
            contact.AccountId = request.AccountId ?? contact.AccountId;
            contact.FirstName = request.FirstName.Trim();
            contact.LastName = request.LastName.Trim();
            contact.Email = request.Email.Trim();
            contact.Phone = request.Phone?.Trim();
            contact.JobTitle = request.JobTitle?.Trim();
            contact.Source = string.IsNullOrWhiteSpace(request.Source) ? contact.Source : request.Source.Trim();
            contact.ExternalId ??= trimmedExtId;
            contact.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        await _db.Entry(contact).Reference(c => c.Account).LoadAsync(ct);

        return Ok(ToDto(contact));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var contact = await _db.Contacts.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contact is null)
        {
            return NotFound();
        }

        _db.Contacts.Remove(contact);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static ContactDto ToDto(Contact c) =>
        new(
            c.Id,
            c.AccountId,
            c.Account?.Name,
            c.FirstName,
            c.LastName,
            c.Email,
            c.Phone,
            c.JobTitle,
            c.Source,
            c.ExternalId,
            c.CreatedAt,
            c.UpdatedAt);
}
