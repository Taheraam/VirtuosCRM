using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CrmApi.Models;

/// <summary>
/// Valid sales pipeline stages for a CRM Deal.
/// </summary>
public static class DealStages
{
    public const string Prospecting = "Prospecting";
    public const string Qualified = "Qualified";
    public const string Proposal = "Proposal";
    public const string Negotiation = "Negotiation";
    public const string ClosedWon = "ClosedWon";
    public const string ClosedLost = "ClosedLost";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Prospecting, Qualified, Proposal, Negotiation, ClosedWon, ClosedLost
    };
}

/// <summary>
/// Represents a sales opportunity / deal linked to an Account and optional Contact.
/// </summary>
public class Deal
{
    public int Id { get; set; }

    public int AccountId { get; set; }
    public Account? Account { get; set; }

    public int? ContactId { get; set; }
    public Contact? Contact { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 1_000_000_000)]
    public decimal Amount { get; set; }

    [Required, MaxLength(40)]
    public string Stage { get; set; } = DealStages.Prospecting;

    public DateTime? CloseDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
