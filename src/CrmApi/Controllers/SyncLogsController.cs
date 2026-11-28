using CrmApi.Data;
using CrmApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SyncLogsController : ControllerBase
{
    private readonly CrmDbContext _db;

    public SyncLogsController(CrmDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SyncLog>>> GetRecent(
        [FromQuery] int limit = 20,
        CancellationToken ct = default)
    {
        var take = Math.Clamp(limit, 1, 100);
        var logs = await _db.SyncLogs
            .AsNoTracking()
            .OrderByDescending(s => s.SyncedAt)
            .Take(take)
            .ToListAsync(ct);

        return Ok(logs);
    }

    [HttpPost]
    public async Task<ActionResult<SyncLog>> Create(
        [FromBody] CreateSyncLogRequest request,
        CancellationToken ct = default)
    {
        var log = new SyncLog
        {
            SourceSystem = request.SourceSystem.Trim(),
            RecordsFetched = request.RecordsFetched,
            RecordsUpserted = request.RecordsUpserted,
            Status = string.IsNullOrWhiteSpace(request.Status) ? "Success" : request.Status.Trim(),
            Message = request.Message?.Trim(),
            SyncedAt = DateTime.UtcNow
        };

        _db.SyncLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetRecent), new { id = log.Id }, log);
    }
}

public class CreateSyncLogRequest
{
    public string SourceSystem { get; set; } = string.Empty;
    public int RecordsFetched { get; set; }
    public int RecordsUpserted { get; set; }
    public string Status { get; set; } = "Success";
    public string? Message { get; set; }
}
