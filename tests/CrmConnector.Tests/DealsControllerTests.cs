using System.Net;
using System.Net.Http.Json;
using CrmApi.Dtos;

namespace CrmConnector.Tests;

public class DealsControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public DealsControllerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetDeals_ReturnsSeededDealsOrderedByAmountDescending()
    {
        var deals = await _client.GetFromJsonAsync<List<DealDto>>("/api/deals");

        Assert.NotNull(deals);
        Assert.True(deals.Count >= 6);
        for (var i = 1; i < deals.Count; i++)
        {
            Assert.True(deals[i - 1].Amount >= deals[i].Amount);
        }
    }

    [Fact]
    public async Task CreateDeal_InvalidStage_ReturnsBadRequest()
    {
        var payload = new CreateDealRequest
        {
            AccountId = 1,
            Title = "Invalid Stage Deal",
            Amount = 5000m,
            Stage = "UnknownStage"
        };

        var resp = await _client.PostAsJsonAsync("/api/deals", payload);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task CreateAndUpdateDealStage_WorksEndToEnd()
    {
        var createPayload = new CreateDealRequest
        {
            AccountId = 1,
            ContactId = 1,
            Title = "Q4 CRM License Expansion",
            Amount = 27500m,
            Stage = "Proposal"
        };

        var createResp = await _client.PostAsJsonAsync("/api/deals", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var created = await createResp.Content.ReadFromJsonAsync<DealDto>();
        Assert.NotNull(created);
        Assert.Equal("Proposal", created.Stage);

        var updatePayload = new UpdateDealRequest
        {
            AccountId = created.AccountId,
            ContactId = created.ContactId,
            Title = created.Title,
            Amount = 30000m,
            Stage = "ClosedWon"
        };

        var updateResp = await _client.PutAsJsonAsync($"/api/deals/{created.Id}", updatePayload);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var updated = await updateResp.Content.ReadFromJsonAsync<DealDto>();
        Assert.NotNull(updated);
        Assert.Equal("ClosedWon", updated.Stage);
        Assert.Equal(30000m, updated.Amount);
    }
}
