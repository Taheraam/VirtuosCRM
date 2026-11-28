using System.ComponentModel.DataAnnotations;

namespace CrmApi.Models;

/// <summary>
/// Represents an individual CRM contact, optionally linked to an Account.
/// </summary>
public class Contact
{
    public int Id { get; set; }

    public int? AccountId { get; set; }
    public Account? Account { get; set; }

    [Required, MaxLength(80)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(180)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? JobTitle { get; set; }

    [Required, MaxLength(50)]
    public string Source { get; set; } = "Manual";

    [MaxLength(100)]
    public string? ExternalId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Deal> Deals { get; set; } = new List<Deal>();
}
