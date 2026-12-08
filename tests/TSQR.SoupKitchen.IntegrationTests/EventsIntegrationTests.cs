using System.Net;
using System.Net.Http.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class EventsIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Create_ReturnsIdAndPersistsPlannedEvent()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());

        var id = await CreateEventAsync(client, "Harvest soup", maxGuests: 40);

        var detail = await GetAsync<EventDetail>(client, $"/api/events/{id}");
        Assert.Equal(id, detail.Id);
        Assert.Equal("Harvest soup", detail.Name);
        Assert.Equal(1, detail.Status);
        Assert.Equal("Planned", detail.StatusName);
        Assert.Equal(40, detail.MaxGuests);
    }

    [Fact]
    public async Task List_PagesAndIsolatesByCommunity()
    {
        using var communityA = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var communityB = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var ownIds = new[]
        {
            await CreateEventAsync(communityA, "A one"),
            await CreateEventAsync(communityA, "A two"),
            await CreateEventAsync(communityA, "A three")
        };
        var otherId = await CreateEventAsync(communityB, "B one");

        var first = await GetAsync<PagedResult<EventListItem>>(communityA, "/api/events?page=1&pageSize=2");
        var second = await GetAsync<PagedResult<EventListItem>>(communityA, "/api/events?page=2&pageSize=2");
        var other = await GetAsync<PagedResult<EventListItem>>(communityB, "/api/events?page=1&pageSize=20");

        Assert.Equal(2, first.Items.Count);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(1, first.Page);
        Assert.Equal(2, first.PageSize);
        Assert.Single(second.Items);
        Assert.Equal(3, second.TotalCount);
        Assert.Equal(2, second.Page);
        Assert.Equal(ownIds.OrderBy(x => x), first.Items.Concat(second.Items).Select(x => x.Id).OrderBy(x => x));
        var single = Assert.Single(other.Items);
        Assert.Equal(otherId, single.Id);
        Assert.Equal(1, other.TotalCount);
    }

    [Fact]
    public async Task GetById_FromOtherCommunity_ReturnsNotFound()
    {
        using var owner = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var stranger = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var id = await CreateEventAsync(owner, "Private event");

        var response = await stranger.GetAsync($"/api/events/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Activate_ChangesStatusToActive()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var id = await CreateEventAsync(client, "Activate me");

        var response = await client.PostAsync($"/api/events/{id}/activate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await GetAsync<EventDetail>(client, $"/api/events/{id}");
        Assert.Equal(2, detail.Status);
    }
}
