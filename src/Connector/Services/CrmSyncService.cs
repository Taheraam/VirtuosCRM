using System.Net.Http.Json;
using System.Text;
using System.Xml.Linq;
using Connector.Models;
using Microsoft.Extensions.Logging;

namespace Connector.Services;

public record SyncSummary(int FetchedCount, int UpsertedCount, bool SoapVerified, string Message);

/// <summary>
/// Orchestrates ETL sync from the public REST API into CrmApi (REST upsert + SOAP verification).
/// </summary>
public class CrmSyncService
{
    private readonly ExternalUsersClient _externalClient;
    private readonly HttpClient _crmHttp;
    private readonly ILogger<CrmSyncService> _logger;

    public CrmSyncService(
        ExternalUsersClient externalClient,
        HttpClient crmHttp,
        ILogger<CrmSyncService> logger)
    {
        _externalClient = externalClient;
        _crmHttp = crmHttp;
        _logger = logger;
    }

    public async Task<SyncSummary> SyncUsersAsync(
        string externalUsersUrl,
        int? maxRecords = null,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Fetching external users from {Url}", externalUsersUrl);
        var users = await _externalClient.FetchUsersAsync(externalUsersUrl, ct);

        if (maxRecords.HasValue && maxRecords.Value > 0)
        {
            users = users.Take(maxRecords.Value).ToList();
        }

        var upserted = 0;
        int? lastContactId = null;

        foreach (var user in users)
        {
            int? accountId = null;
            if (!string.IsNullOrWhiteSpace(user.Company?.Name))
            {
                var accountPayload = new
                {
                    Name = user.Company.Name,
                    Industry = "B2B Services",
                    Website = string.IsNullOrWhiteSpace(user.Website) ? null : $"https://{user.Website}",
                    City = user.Address?.City,
                    ExternalId = $"ext-acct-{user.Id}"
                };

                var acctResp = await _crmHttp.PostAsJsonAsync("api/accounts/upsert", accountPayload, ct);
                acctResp.EnsureSuccessStatusCode();
                var account = await acctResp.Content.ReadFromJsonAsync<CrmAccountResponse>(cancellationToken: ct);
                accountId = account?.Id;
            }

            var (firstName, lastName) = SplitFullName(user.Name);
            var contactPayload = new
            {
                AccountId = accountId,
                FirstName = firstName,
                LastName = lastName,
                Email = user.Email,
                Phone = user.Phone,
                JobTitle = string.IsNullOrWhiteSpace(user.Company?.CatchPhrase)
                    ? "Account Stakeholder"
                    : Truncate(user.Company.CatchPhrase, 100),
                Source = "Connector",
                ExternalId = $"ext-user-{user.Id}"
            };

            var contactResp = await _crmHttp.PostAsJsonAsync("api/contacts/upsert", contactPayload, ct);
            contactResp.EnsureSuccessStatusCode();
            var savedContact = await contactResp.Content.ReadFromJsonAsync<CrmContactResponse>(cancellationToken: ct);

            if (savedContact is not null)
            {
                lastContactId = savedContact.Id;
                upserted++;
                _logger.LogInformation(
                    "Upserted contact #{Id} ({Email}) -> AccountId={AccountId}",
                    savedContact.Id, savedContact.Email, savedContact.AccountId);
            }
        }

        var soapVerified = false;
        if (lastContactId.HasValue)
        {
            soapVerified = await VerifySoapLookupAsync(lastContactId.Value, ct);
        }

        var message = $"Synced {upserted}/{users.Count} contacts. SOAP check={(soapVerified ? "OK" : "Skipped")}.";
        await LogSyncRunAsync(users.Count, upserted, "Success", message, ct);

        return new SyncSummary(users.Count, upserted, soapVerified, message);
    }

    /// <summary>
    /// Calls the CrmApi CoreWCF SOAP endpoint directly using a SOAP 1.1 XML envelope.
    /// </summary>
    public async Task<bool> VerifySoapLookupAsync(int contactId, CancellationToken ct = default)
    {
        var soapEnvelope = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                              xmlns:crm="http://virtuos.lab/crm/soap">
              <soapenv:Header/>
              <soapenv:Body>
                <crm:GetContactById>
                  <crm:id>{contactId}</crm:id>
                </crm:GetContactById>
              </soapenv:Body>
            </soapenv:Envelope>
            """;

        using var request = new HttpRequestMessage(HttpMethod.Post, "soap/CrmService.svc");
        request.Headers.Add("SOAPAction", "\"http://virtuos.lab/crm/soap/ICrmSoapService/GetContactById\"");
        request.Content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");

        var response = await _crmHttp.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("SOAP verification returned status {StatusCode}", response.StatusCode);
            return false;
        }

        var xml = await response.Content.ReadAsStringAsync(ct);
        var doc = XDocument.Parse(xml);
        var emailNode = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Email");
        _logger.LogInformation("SOAP GetContactByIdAsync verified Email={Email}", emailNode?.Value ?? "(none)");
        return emailNode is not null;
    }

    private async Task LogSyncRunAsync(
        int fetched,
        int upserted,
        string status,
        string message,
        CancellationToken ct)
    {
        var logPayload = new
        {
            SourceSystem = "JsonPlaceholderUsers",
            RecordsFetched = fetched,
            RecordsUpserted = upserted,
            Status = status,
            Message = message
        };

        var resp = await _crmHttp.PostAsJsonAsync("api/synclogs", logPayload, ct);
        resp.EnsureSuccessStatusCode();
    }

    public static (string FirstName, string LastName) SplitFullName(string fullName)
    {
        var parts = fullName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => !p.EndsWith('.')) // strip titles like Mr. / Mrs.
            .ToArray();

        if (parts.Length == 0)
        {
            return ("Unknown", "Contact");
        }

        if (parts.Length == 1)
        {
            return (parts[0], "Contact");
        }

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }

    private static string Truncate(string value, int maxLen) =>
        value.Length <= maxLen ? value : value[..maxLen];
}
