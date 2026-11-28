using CrmApi.Data;
using CrmApi.Dtos;
using CrmApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly CrmDbContext _db;

    public AccountsController(CrmDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AccountDto>>> GetAll(
        [FromQuery] string? externalId,
        CancellationToken ct)
    {
        var query = _db.Accounts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(externalId))
        {
            query = query.Where(a => a.ExternalId == externalId);
        }

        var accounts = await query
            .OrderBy(a => a.Name)
            .Select(a => new AccountDto(
                a.Id,
                a.Name,
                a.Industry,
                a.Website,
                a.City,
                a.ExternalId,
                a.CreatedAt))
            .ToListAsync(ct);

        return Ok(accounts);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AccountDto>> GetById(int id, CancellationToken ct)
    {
        var account = await _db.Accounts
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AccountDto(
                a.Id,
                a.Name,
                a.Industry,
                a.Website,
                a.City,
                a.ExternalId,
                a.CreatedAt))
            .FirstOrDefaultAsync(ct);

        return account is null ? NotFound() : Ok(account);
    }

    [HttpPost]
    public async Task<ActionResult<AccountDto>> Create(
        [FromBody] UpsertAccountRequest request,
        CancellationToken ct)
    {
        var account = new Account
        {
            Name = request.Name.Trim(),
            Industry = request.Industry?.Trim(),
            Website = request.Website?.Trim(),
            City = request.City?.Trim(),
            ExternalId = string.IsNullOrWhiteSpace(request.ExternalId) ? null : request.ExternalId.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync(ct);

        var dto = ToDto(account);
        return CreatedAtAction(nameof(GetById), new { id = account.Id }, dto);
    }

    /// <summary>
    /// Idempotent upsert used by external connectors (matches on ExternalId or Account Name).
    /// </summary>
    [HttpPost("upsert")]
    public async Task<ActionResult<AccountDto>> Upsert(
        [FromBody] UpsertAccountRequest request,
        CancellationToken ct)
    {
        var trimmedName = request.Name.Trim();
        var trimmedExtId = string.IsNullOrWhiteSpace(request.ExternalId) ? null : request.ExternalId.Trim();

        Account? existing = null;
        if (trimmedExtId is not null)
        {
            existing = await _db.Accounts.FirstOrDefaultAsync(a => a.ExternalId == trimmedExtId, ct);
        }

        existing ??= await _db.Accounts.FirstOrDefaultAsync(
            a => a.Name.ToLower() == trimmedName.ToLower(), ct);

        if (existing is null)
        {
            existing = new Account
            {
                Name = trimmedName,
                Industry = request.Industry?.Trim(),
                Website = request.Website?.Trim(),
                City = request.City?.Trim(),
                ExternalId = trimmedExtId,
                CreatedAt = DateTime.UtcNow
            };
            _db.Accounts.Add(existing);
        }
        else
        {
            existing.Name = trimmedName;
            existing.Industry = request.Industry?.Trim() ?? existing.Industry;
            existing.Website = request.Website?.Trim() ?? existing.Website;
            existing.City = request.City?.Trim() ?? existing.City;
            existing.ExternalId ??= trimmedExtId;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ToDto(existing));
    }

    private static AccountDto ToDto(Account a) =>
        new(a.Id, a.Name, a.Industry, a.Website, a.City, a.ExternalId, a.CreatedAt);
}
