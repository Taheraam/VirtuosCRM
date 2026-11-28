using System.Text.Json.Serialization;

namespace Connector.Models;

public class ExternalUserDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
    public ExternalAddressDto? Address { get; set; }
    public ExternalCompanyDto? Company { get; set; }
}

public class ExternalAddressDto
{
    public string City { get; set; } = string.Empty;
}

public class ExternalCompanyDto
{
    public string Name { get; set; } = string.Empty;
    public string CatchPhrase { get; set; } = string.Empty;

    [JsonPropertyName("bs")]
    public string BusinessSummary { get; set; } = string.Empty;
}

public class CrmAccountResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ExternalId { get; set; }
}

public class CrmContactResponse
{
    public int Id { get; set; }
    public int? AccountId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
}
