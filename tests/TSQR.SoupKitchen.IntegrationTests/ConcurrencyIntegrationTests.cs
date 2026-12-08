using System.Net;
using System.Text.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class ConcurrencyIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Activate_WhenRowVersionIsStale_Returns409()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var id = await CreateEventAsync(client, "Stale event");

        HttpResponseMessage response;
        Fixture.Bump.Armed = true;
        try
        {
            response = await client.PostAsync($"/api/events/{id}/activate", null);
        }
        finally
        {
            Fixture.Bump.Armed = false;
        }

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("Events", problem.RootElement.GetProperty("entity").GetString());
        var detail = await GetAsync<EventDetail>(client, $"/api/events/{id}");
        Assert.Equal(1, detail.Status);
        Assert.Equal("Planned", detail.StatusName);
    }
}
