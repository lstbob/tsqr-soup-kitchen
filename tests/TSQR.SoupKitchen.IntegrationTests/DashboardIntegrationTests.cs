using System.Net.Http.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class DashboardIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Stats_CountOnlyTheCommunityRows()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Stats event");
        await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/guests", new CreateGuestRequest(eventId, "Group", null, 3)));
        await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(eventId, "Donor", "Rice", 4, null)));

        var otherEventId = await CreateEventAsync(other, "Foreign stats event");
        await CreateEventAsync(other, "Second foreign event");
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/guests", new CreateGuestRequest(otherEventId, "Foreign group", null, 5)));
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(otherEventId, "Donor", "Beans", 2, null)));
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(otherEventId, 5, 1, null, null)));

        var stats = await GetAsync<DashboardStats>(client, "/api/dashboard/stats");

        Assert.Equal(1, stats.TotalEvents);
        Assert.Equal(3, stats.TotalGuests);
        Assert.Equal(1, stats.TotalDonations);
        Assert.Equal(0, stats.TotalVolunteers);
    }
}
