using CrmApi.Data;
using CrmApi.Dtos;
using CrmApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DealsController : ControllerBase
{
    private readonly CrmDbContext _db;

    public DealsController(CrmDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DealDto>>> GetAll(
        [FromQuery] string? stage,
        [FromQuery] int? accountId,
        CancellationToken ct)
    {
        var query = _db.Deals
            .AsNoTracking()
            .Include(d => d.Account)
            .Include(d => d.Contact)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(stage))
        {
            query = query.Where(d => d.Stage == stage.Trim());
        }

        if (accountId.HasValue)
        {
            query = query.Where(d => d.AccountId == accountId.Value);
        }

        var deals = await query
            .Select(d => new DealDto(
                d.Id,
                d.AccountId,
                d.Account != null ? d.Account.Name : null,
                d.ContactId,
                d.Contact != null ? d.Contact.FirstName + " " + d.Contact.LastName : null,
                d.Title,
                d.Amount,
                d.Stage,
                d.CloseDate,
                d.CreatedAt))
            .ToListAsync(ct);

        // SQLite cannot translate decimal ORDER BY in SQL; sort in memory after projection.
        return Ok(deals.OrderByDescending(d => d.Amount).ThenBy(d => d.Id).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DealDto>> GetById(int id, CancellationToken ct)
    {
        var deal = await _db.Deals
            .AsNoTracking()
            .Include(d => d.Account)
            .Include(d => d.Contact)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

        return deal is null ? NotFound() : Ok(ToDto(deal));
    }

    [HttpPost]
    public async Task<ActionResult<DealDto>> Create(
        [FromBody] CreateDealRequest request,
        CancellationToken ct)
    {
        if (!DealStages.All.Contains(request.Stage.Trim()))
        {
            return BadRequest(new { message = $"Invalid stage '{request.Stage}'. Allowed: {string.Join(", ", DealStages.All)}" });
        }

        if (!await _db.Accounts.AnyAsync(a => a.Id == request.AccountId, ct))
        {
            return BadRequest(new { message = $"AccountId {request.AccountId} does not exist." });
        }

        if (request.ContactId.HasValue &&
            !await _db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, ct))
        {
            return BadRequest(new { message = $"ContactId {request.ContactId.Value} does not exist." });
        }

        var canonicalStage = DealStages.All.First(s => s.Equals(request.Stage.Trim(), StringComparison.OrdinalIgnoreCase));

        var deal = new Deal
        {
            AccountId = request.AccountId,
            ContactId = request.ContactId,
            Title = request.Title.Trim(),
            Amount = request.Amount,
            Stage = canonicalStage,
            CloseDate = request.CloseDate,
            CreatedAt = DateTime.UtcNow
        };

        _db.Deals.Add(deal);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(deal).Reference(d => d.Account).LoadAsync(ct);
        await _db.Entry(deal).Reference(d => d.Contact).LoadAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = deal.Id }, ToDto(deal));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DealDto>> Update(
        int id,
        [FromBody] UpdateDealRequest request,
        CancellationToken ct)
    {
        var deal = await _db.Deals.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return NotFound();
        }

        if (!DealStages.All.Contains(request.Stage.Trim()))
        {
            return BadRequest(new { message = $"Invalid stage '{request.Stage}'." });
        }

        if (!await _db.Accounts.AnyAsync(a => a.Id == request.AccountId, ct))
        {
            return BadRequest(new { message = $"AccountId {request.AccountId} does not exist." });
        }

        if (request.ContactId.HasValue &&
            !await _db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, ct))
        {
            return BadRequest(new { message = $"ContactId {request.ContactId.Value} does not exist." });
        }

        deal.AccountId = request.AccountId;
        deal.ContactId = request.ContactId;
        deal.Title = request.Title.Trim();
        deal.Amount = request.Amount;
        deal.Stage = DealStages.All.First(s => s.Equals(request.Stage.Trim(), StringComparison.OrdinalIgnoreCase));
        deal.CloseDate = request.CloseDate;

        await _db.SaveChangesAsync(ct);
        await _db.Entry(deal).Reference(d => d.Account).LoadAsync(ct);
        await _db.Entry(deal).Reference(d => d.Contact).LoadAsync(ct);

        return Ok(ToDto(deal));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deal = await _db.Deals.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return NotFound();
        }

        _db.Deals.Remove(deal);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static DealDto ToDto(Deal d) =>
        new(
            d.Id,
            d.AccountId,
            d.Account?.Name,
            d.ContactId,
            d.Contact is null ? null : $"{d.Contact.FirstName} {d.Contact.LastName}",
            d.Title,
            d.Amount,
            d.Stage,
            d.CloseDate,
            d.CreatedAt);
}
