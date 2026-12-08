using System.Net.Http.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class GuestsIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Create_ReturnsIdAndListsGuest()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Guest event");

        var response = await client.PostAsJsonAsync(
            "/api/guests",
            new CreateGuestRequest(eventId, "Ada Guest", "ada@example.test", 3));
        var guestId = await ReadIdAsync(response);

        var page = await GetAsync<PagedResult<GuestListItem>>(
            client, $"/api/guests?eventId={eventId}&page=1&pageSize=20");
        var guest = Assert.Single(page.Items);
        Assert.Equal(guestId, guest.Id);
        Assert.Equal(eventId, guest.EventId);
        Assert.Equal("Guest event", guest.EventName);
        Assert.Equal("Ada Guest", guest.Name);
        Assert.Equal("ada@example.test", guest.ContactInfo);
        Assert.Equal(3, guest.GuestCount);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_Pages()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Paged guests");
        var otherEventId = await CreateEventAsync(other, "Other guests");
        var created = new List<int>();
        foreach (var name in new[] { "Guest one", "Guest two", "Guest three" })
        {
            created.Add(await ReadIdAsync(await client.PostAsJsonAsync(
                "/api/guests", new CreateGuestRequest(eventId, name, null, 1))));
        }
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/guests", new CreateGuestRequest(otherEventId, "Foreign guest", null, 1)));

        var first = await GetAsync<PagedResult<GuestListItem>>(client, "/api/guests?page=1&pageSize=2");
        var second = await GetAsync<PagedResult<GuestListItem>>(client, "/api/guests?page=2&pageSize=2");

        Assert.Equal(2, first.Items.Count);
        Assert.Single(second.Items);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(3, second.TotalCount);
        Assert.Equal(created.OrderBy(x => x), first.Items.Concat(second.Items).Select(x => x.Id).OrderBy(x => x));
    }
}
