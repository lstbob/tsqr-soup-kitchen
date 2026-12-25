using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Npgsql;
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

    [Fact]
    public async Task Create_DoesNotChangeEventRowVersion()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Row version create");
        var before = await EventRowVersionAsync(eventId);

        await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(eventId, "Farm", "Beans", 4, null)));

        Assert.Equal(before, await EventRowVersionAsync(eventId));
    }

    [Fact]
    public async Task CorrectQuantity_DoesNotChangeEventRowVersion_AndStoresQuantity()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Row version correct");
        var donationId = await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(eventId, "Farm", "Beans", 4, null)));
        var before = await EventRowVersionAsync(eventId);

        var response = await client.PostAsJsonAsync(
            $"/api/donations/{donationId}/quantity", new CorrectDonationQuantityRequest(eventId, 11));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(before, await EventRowVersionAsync(eventId));
        var page = await GetAsync<PagedResult<DonationListItem>>(
            client, $"/api/donations?eventId={eventId}&page=1&pageSize=20");
        Assert.Equal(11, Assert.Single(page.Items).Quantity);
    }

    [Fact]
    public async Task Create_ForEventOfOtherCommunity_Returns404()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var foreignEventId = await CreateEventAsync(other, "Foreign event");

        var response = await client.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(foreignEventId, "Farm", "Beans", 4, null));

        await AssertNotFoundAsync(response, "EventNotFound");
    }

    [Fact]
    public async Task CorrectQuantity_ForEventOfOtherCommunity_Returns404()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var foreignEventId = await CreateEventAsync(other, "Foreign event");
        var foreignDonationId = await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(foreignEventId, "Farm", "Beans", 4, null)));

        var response = await client.PostAsJsonAsync(
            $"/api/donations/{foreignDonationId}/quantity",
            new CorrectDonationQuantityRequest(foreignEventId, 9));

        await AssertNotFoundAsync(response, "EventNotFound");
        var page = await GetAsync<PagedResult<DonationListItem>>(
            other, $"/api/donations?eventId={foreignEventId}&page=1&pageSize=20");
        Assert.Equal(4, Assert.Single(page.Items).Quantity);
    }

    [Fact]
    public async Task CorrectQuantity_ForDonationOfOtherCommunity_Returns404()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Own event");
        var foreignEventId = await CreateEventAsync(other, "Foreign event");
        var foreignDonationId = await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(foreignEventId, "Farm", "Beans", 4, null)));

        var response = await client.PostAsJsonAsync(
            $"/api/donations/{foreignDonationId}/quantity", new CorrectDonationQuantityRequest(eventId, 9));

        await AssertNotFoundAsync(response, "DonationNotFound");
    }

    [Fact]
    public async Task ParallelCorrections_OfSameDonation_GiveOne409()
    {
        var communityId = SoupKitchenApiFixture.NextCommunityId();
        using var first = Fixture.CreateManagerClient(communityId);
        using var second = Fixture.CreateManagerClient(communityId);
        var eventId = await CreateEventAsync(first, "Parallel corrections");
        var donationId = await ReadIdAsync(await first.PostAsJsonAsync(
            "/api/donations", new CreateDonationRequest(eventId, "Farm", "Beans", 4, null)));

        Fixture.DonationGate.Arm(2);
        HttpResponseMessage[] responses;
        try
        {
            responses = await Task.WhenAll(
                first.PostAsJsonAsync(
                    $"/api/donations/{donationId}/quantity", new CorrectDonationQuantityRequest(eventId, 9)),
                second.PostAsJsonAsync(
                    $"/api/donations/{donationId}/quantity", new CorrectDonationQuantityRequest(eventId, 12)));
        }
        finally
        {
            Fixture.DonationGate.Disarm();
        }

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        var loser = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        using var problem = await JsonDocument.ParseAsync(await loser.Content.ReadAsStreamAsync());
        Assert.Equal("Donations", problem.RootElement.GetProperty("entity").GetString());
        var expected = responses[0] == winner ? 9 : 12;
        var page = await GetAsync<PagedResult<DonationListItem>>(
            first, $"/api/donations?eventId={eventId}&page=1&pageSize=20");
        Assert.Equal(expected, Assert.Single(page.Items).Quantity);
    }

    private async Task<long> EventRowVersionAsync(int eventId)
    {
        await using var connection = new NpgsqlConnection(Fixture.ConnectionString);
        return await connection.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Events WHERE Id = @Id", new { Id = eventId });
    }

    private static async Task AssertNotFoundAsync(HttpResponseMessage response, string code)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }
}
