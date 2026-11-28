using System.Net;
using System.Net.Http.Json;
using System.Text;
using Connector.Services;
using CrmApi.Dtos;
using Microsoft.Extensions.Logging.Abstractions;

namespace CrmConnector.Tests;

public class ConnectorSyncTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _crmClient;

    public ConnectorSyncTests(TestWebApplicationFactory factory)
    {
        _crmClient = factory.CreateClient();
    }

    [Fact]
    public async Task SyncUsersAsync_PullsExternalUsersAndUpsertsIdempotently()
    {
        const string fakeExternalJson = """
            [
              {
                "id": 901,
                "name": "Mrs. Clara Oswald",
                "username": "coswald",
                "email": "clara.oswald@tardis.example.org",
                "phone": "555-9010",
                "website": "tardis.example.org",
                "address": { "city": "London" },
                "company": {
                  "name": "Coal Hill Labs",
                  "catchPhrase": "Adaptive temporal data pipelines",
                  "bs": "synergize crm workflows"
                }
              },
              {
                "id": 902,
                "name": "Arthur Pendelton",
                "username": "apendelton",
                "email": "arthur@orbital.example.org",
                "phone": "555-9020",
                "website": "orbital.example.org",
                "address": { "city": "Boston" },
                "company": {
                  "name": "Orbital Analytics",
                  "catchPhrase": "Real-time cloud telemetry",
                  "bs": "integrate enterprise systems"
                }
              }
            ]
            """;

        var fakeExternalHttp = new HttpClient(new StubJsonMessageHandler(fakeExternalJson))
        {
            BaseAddress = new Uri("https://mock.external.local/")
        };
        var externalClient = new ExternalUsersClient(fakeExternalHttp);
        var syncService = new CrmSyncService(externalClient, _crmClient, NullLogger<CrmSyncService>.Instance);

        // First sync run creates accounts + contacts + verifies SOAP
        var summary1 = await syncService.SyncUsersAsync("users");
        Assert.Equal(2, summary1.FetchedCount);
        Assert.Equal(2, summary1.UpsertedCount);
        Assert.True(summary1.SoapVerified);

        // Second sync run must remain idempotent (no duplicate contacts)
        var summary2 = await syncService.SyncUsersAsync("users");
        Assert.Equal(2, summary2.UpsertedCount);

        var contacts = await _crmClient.GetFromJsonAsync<List<ContactDto>>("/api/contacts?externalId=ext-user-901");
        Assert.NotNull(contacts);
        Assert.Single(contacts);
        Assert.Equal("Clara", contacts[0].FirstName);
        Assert.Equal("Oswald", contacts[0].LastName);
        Assert.Equal("Connector", contacts[0].Source);
        Assert.Equal("Coal Hill Labs", contacts[0].AccountName);
    }

    private sealed class StubJsonMessageHandler : HttpMessageHandler
    {
        private readonly string _json;

        public StubJsonMessageHandler(string json) => _json = json;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }
}
