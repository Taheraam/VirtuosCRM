using System.Net;
using System.Net.Http.Json;
using CrmApi.Dtos;

namespace CrmConnector.Tests;

public class ContactsControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ContactsControllerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetContacts_ReturnsSeededContacts()
    {
        var contacts = await _client.GetFromJsonAsync<List<ContactDto>>("/api/contacts");

        Assert.NotNull(contacts);
        Assert.True(contacts.Count >= 5);
        Assert.Contains(contacts, c => c.Email == "maya.lin@northwind.example.com");
    }

    [Fact]
    public async Task CreateUpdateDelete_ContactLifecycle_WorksEndToEnd()
    {
        var createPayload = new CreateContactRequest
        {
            FirstName = "Grace",
            LastName = "Hopper",
            Email = $"grace.hopper.{Guid.NewGuid():N}@navy.mil",
            Phone = "+1-555-0100",
            JobTitle = "Rear Admiral"
        };

        var createResp = await _client.PostAsJsonAsync("/api/contacts", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var created = await createResp.Content.ReadFromJsonAsync<ContactDto>();
        Assert.NotNull(created);
        Assert.Equal("Grace", created.FirstName);
        Assert.Equal("Manual", created.Source);

        var updatePayload = new UpdateContactRequest
        {
            AccountId = 1,
            FirstName = "Grace",
            LastName = "Hopper",
            Email = created.Email,
            Phone = "+1-555-0199",
            JobTitle = "Compiler Pioneer"
        };

        var updateResp = await _client.PutAsJsonAsync($"/api/contacts/{created.Id}", updatePayload);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var updated = await updateResp.Content.ReadFromJsonAsync<ContactDto>();
        Assert.NotNull(updated);
        Assert.Equal("Compiler Pioneer", updated.JobTitle);
        Assert.Equal(1, updated.AccountId);

        var deleteResp = await _client.DeleteAsync($"/api/contacts/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var getDeletedResp = await _client.GetAsync($"/api/contacts/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedResp.StatusCode);
    }

    [Fact]
    public async Task CreateContact_DuplicateEmail_ReturnsConflict()
    {
        var payload = new CreateContactRequest
        {
            FirstName = "Duplicate",
            LastName = "User",
            Email = "maya.lin@northwind.example.com"
        };

        var resp = await _client.PostAsJsonAsync("/api/contacts", payload);

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task UpsertContact_SameExternalId_IsIdempotent()
    {
        var extId = $"ext-test-{Guid.NewGuid():N}";
        var firstPayload = new CreateContactRequest
        {
            FirstName = "Alan",
            LastName = "Turing",
            Email = $"alan.{Guid.NewGuid():N}@bletchley.org",
            Source = "Connector",
            ExternalId = extId
        };

        var resp1 = await _client.PostAsJsonAsync("/api/contacts/upsert", firstPayload);
        resp1.EnsureSuccessStatusCode();
        var saved1 = await resp1.Content.ReadFromJsonAsync<ContactDto>();

        var secondPayload = new CreateContactRequest
        {
            FirstName = "Alan",
            LastName = "Turing",
            Email = firstPayload.Email,
            JobTitle = "Cryptanalyst",
            Source = "Connector",
            ExternalId = extId
        };

        var resp2 = await _client.PostAsJsonAsync("/api/contacts/upsert", secondPayload);
        resp2.EnsureSuccessStatusCode();
        var saved2 = await resp2.Content.ReadFromJsonAsync<ContactDto>();

        Assert.NotNull(saved1);
        Assert.NotNull(saved2);
        Assert.Equal(saved1.Id, saved2.Id);
        Assert.Equal("Cryptanalyst", saved2.JobTitle);
    }
}
