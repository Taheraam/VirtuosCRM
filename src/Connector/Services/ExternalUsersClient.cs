using System.Net.Http.Json;
using Connector.Models;

namespace Connector.Services;

/// <summary>
/// Typed HTTP client that pulls contact/company data from a public REST API.
/// </summary>
public class ExternalUsersClient
{
    private readonly HttpClient _http;

    public ExternalUsersClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<IReadOnlyList<ExternalUserDto>> FetchUsersAsync(
        string endpointUrl = "users",
        CancellationToken ct = default)
    {
        var users = await _http.GetFromJsonAsync<List<ExternalUserDto>>(endpointUrl, ct);
        return users ?? [];
    }
}
