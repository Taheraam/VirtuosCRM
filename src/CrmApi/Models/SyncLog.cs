using System.ComponentModel.DataAnnotations;

namespace CrmApi.Models;

/// <summary>
/// Audit record written whenever an external connector synchronizes data into the CRM.
/// </summary>
public class SyncLog
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string SourceSystem { get; set; } = string.Empty;

    public int RecordsFetched { get; set; }
    public int RecordsUpserted { get; set; }

    [Required, MaxLength(30)]
    public string Status { get; set; } = "Success";

    [MaxLength(500)]
    public string? Message { get; set; }

    public DateTime SyncedAt { get; set; } = DateTime.UtcNow;
}
