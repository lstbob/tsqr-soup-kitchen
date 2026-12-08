using System.Net.Http.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class VolunteersIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Create_ReturnsIdAndListsVolunteer()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Volunteer event");

        var response = await client.PostAsJsonAsync(
            "/api/volunteers",
            new CreateVolunteerRequest(eventId, 77, 1, 3.5m, "Bring an apron"));
        var volunteerId = await ReadIdAsync(response);

        var page = await GetAsync<PagedResult<VolunteerListItem>>(
            client, $"/api/volunteers?eventId={eventId}&page=1&pageSize=20");
        var volunteer = Assert.Single(page.Items);
        Assert.Equal(volunteerId, volunteer.Id);
        Assert.Equal(eventId, volunteer.EventId);
        Assert.Equal("Volunteer event", volunteer.EventName);
        Assert.Equal(77, volunteer.MemberId);
        Assert.Equal("Member #77", volunteer.MemberName);
        Assert.Equal(1, volunteer.Role);
        Assert.Equal("Cook", volunteer.RoleName);
        Assert.Equal(3.5m, volunteer.HoursScheduled);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_Pages()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Paged volunteers");
        var otherEventId = await CreateEventAsync(other, "Other volunteers");
        var created = new List<int>();
        foreach (var memberId in new[] { 101, 102, 103 })
        {
            created.Add(await ReadIdAsync(await client.PostAsJsonAsync(
                "/api/volunteers", new CreateVolunteerRequest(eventId, memberId, 2, null, null))));
        }
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(otherEventId, 999, 2, null, null)));

        var first = await GetAsync<PagedResult<VolunteerListItem>>(client, "/api/volunteers?page=1&pageSize=2");
        var second = await GetAsync<PagedResult<VolunteerListItem>>(client, "/api/volunteers?page=2&pageSize=2");

        Assert.Equal(2, first.Items.Count);
        Assert.Single(second.Items);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(3, second.TotalCount);
        Assert.Equal(created, first.Items.Concat(second.Items).Select(x => x.Id));
    }
}
