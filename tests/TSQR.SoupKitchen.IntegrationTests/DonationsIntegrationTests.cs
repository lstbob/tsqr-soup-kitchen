using System.Net.Http.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class DonationsIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Create_ReturnsIdAndListsDonation()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Donation event");

        var response = await client.PostAsJsonAsync(
            "/api/donations",
            new CreateDonationRequest(eventId, "Local farm", "Potatoes", 25, "Fresh"));
        var donationId = await ReadIdAsync(response);

        var page = await GetAsync<PagedResult<DonationListItem>>(
            client, $"/api/donations?eventId={eventId}&page=1&pageSize=20");
        var donation = Assert.Single(page.Items);
        Assert.Equal(donationId, donation.Id);
        Assert.Equal(eventId, donation.EventId);
        Assert.Equal("Donation event", donation.EventName);
        Assert.Equal("Local farm", donation.DonorName);
        Assert.Equal("Potatoes", donation.Item);
        Assert.Equal(25, donation.Quantity);
        Assert.Equal("Fresh", donation.Notes);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_Pages()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Paged donations");
        var otherEventId = await CreateEventAsync(other, "Other donations");
        var created = new List<int>();
        foreach (var item in new[] { "Carrots", "Onions", "Flour" })
        {
            created.Add(await ReadIdAsync(await client.PostAsJsonAsync(
                "/api/donations", new CreateDonationRequest(eventId, "Donor", item, 5, null))));
        }
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(otherEventId, "Donor", "Foreign", 5, null)));

        var first = await GetAsync<PagedResult<DonationListItem>>(client, "/api/donations?page=1&pageSize=2");
        var second = await GetAsync<PagedResult<DonationListItem>>(client, "/api/donations?page=2&pageSize=2");

        Assert.Equal(2, first.Items.Count);
        Assert.Single(second.Items);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(3, second.TotalCount);
        Assert.Equal(created.OrderBy(x => x), first.Items.Concat(second.Items).Select(x => x.Id).OrderBy(x => x));
    }
}
