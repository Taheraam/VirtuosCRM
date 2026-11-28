using System.ComponentModel.DataAnnotations;

namespace CrmApi.Dtos;

public record AccountDto(
    int Id,
    string Name,
    string? Industry,
    string? Website,
    string? City,
    string? ExternalId,
    DateTime CreatedAt);

public class UpsertAccountRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Industry { get; set; }

    [MaxLength(255)]
    public string? Website { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? ExternalId { get; set; }
}

public record ContactDto(
    int Id,
    int? AccountId,
    string? AccountName,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? JobTitle,
    string Source,
    string? ExternalId,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public class CreateContactRequest
{
    public int? AccountId { get; set; }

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

    [MaxLength(50)]
    public string Source { get; set; } = "Manual";

    [MaxLength(100)]
    public string? ExternalId { get; set; }
}

public class UpdateContactRequest
{
    public int? AccountId { get; set; }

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
}

public record DealDto(
    int Id,
    int AccountId,
    string? AccountName,
    int? ContactId,
    string? ContactName,
    string Title,
    decimal Amount,
    string Stage,
    DateTime? CloseDate,
    DateTime CreatedAt);

public class CreateDealRequest
{
    [Range(1, int.MaxValue)]
    public int AccountId { get; set; }

    public int? ContactId { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [Range(0, 1_000_000_000)]
    public decimal Amount { get; set; }

    [Required, MaxLength(40)]
    public string Stage { get; set; } = "Prospecting";

    public DateTime? CloseDate { get; set; }
}

public class UpdateDealRequest
{
    [Range(1, int.MaxValue)]
    public int AccountId { get; set; }

    public int? ContactId { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [Range(0, 1_000_000_000)]
    public decimal Amount { get; set; }

    [Required, MaxLength(40)]
    public string Stage { get; set; } = "Prospecting";

    public DateTime? CloseDate { get; set; }
}
