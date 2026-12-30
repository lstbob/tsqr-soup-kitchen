using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Npgsql;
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

    private const string DuplicateMessage = "Member is already signed up for this event.";

    [Fact]
    public async Task SignUp_DoesNotChangeEventRowVersion()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Row version sign-up");
        var before = await EventRowVersionAsync(eventId);

        await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(eventId, 42, 1, null, null)));

        Assert.Equal(before, await EventRowVersionAsync(eventId));
    }

    [Fact]
    public async Task ConfirmAndCancel_DoNotChangeEventRowVersion()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Row version transitions");
        var volunteerId = await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(eventId, 42, 1, null, null)));
        var before = await EventRowVersionAsync(eventId);

        var confirm = await client.PostAsJsonAsync(
            $"/api/volunteers/{volunteerId}/confirm", new VolunteerTransitionRequest(eventId));
        var cancel = await client.PostAsJsonAsync(
            $"/api/volunteers/{volunteerId}/cancel", new VolunteerTransitionRequest(eventId));

        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(before, await EventRowVersionAsync(eventId));
        Assert.Equal(new[] { 3 }, await StatusesAsync(eventId));
    }

    [Fact]
    public async Task DuplicateSignUp_Returns400AndStoresOneRow()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Duplicate sign-up");
        await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(eventId, 42, 1, null, null)));

        var response = await client.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(eventId, 42, 2, null, null));

        await AssertDuplicateAsync(response);
        Assert.Single(await StatusesAsync(eventId));
    }

    [Fact]
    public async Task SignUpAfterCancellation_Succeeds()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Second chance");
        var volunteerId = await ReadIdAsync(await client.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(eventId, 42, 1, null, null)));
        var cancel = await client.PostAsJsonAsync(
            $"/api/volunteers/{volunteerId}/cancel", new VolunteerTransitionRequest(eventId));
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);

        var again = await client.PostAsJsonAsync(
            "/api/volunteers", new CreateVolunteerRequest(eventId, 42, 1, null, null));

        await ReadIdAsync(again);
        Assert.Equal(new[] { 3, 1 }, await StatusesAsync(eventId));
    }

    [Fact]
    public async Task ParallelSignUps_OfSameMember_StoreOneRowAndReturnValidationError()
    {
        var communityId = SoupKitchenApiFixture.NextCommunityId();
        using var first = Fixture.CreateManagerClient(communityId);
        using var second = Fixture.CreateManagerClient(communityId);
        var eventId = await CreateEventAsync(first, "Parallel sign-ups");

        Fixture.VolunteerGate.Arm(2);
        HttpResponseMessage[] responses;
        try
        {
            responses = await Task.WhenAll(
                first.PostAsJsonAsync("/api/volunteers", new CreateVolunteerRequest(eventId, 42, 1, null, null)),
                second.PostAsJsonAsync("/api/volunteers", new CreateVolunteerRequest(eventId, 42, 2, null, null)));
        }
        finally
        {
            Fixture.VolunteerGate.Disarm();
        }

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        var loser = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.BadRequest);
        await AssertDuplicateAsync(loser);
        Assert.Single(await StatusesAsync(eventId));
    }

    private static async Task AssertDuplicateAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("CreateFailed", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(DuplicateMessage, body.RootElement.GetProperty("message").GetString());
    }

    private async Task<long> EventRowVersionAsync(int eventId)
    {
        await using var connection = new NpgsqlConnection(Fixture.ConnectionString);
        return await connection.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Events WHERE Id = @Id", new { Id = eventId });
    }

    private async Task<int[]> StatusesAsync(int eventId)
    {
        await using var connection = new NpgsqlConnection(Fixture.ConnectionString);
        var statuses = await connection.QueryAsync<int>(
            "SELECT Status FROM Volunteers WHERE EventId = @EventId AND DeletedAt IS NULL ORDER BY Id",
            new { EventId = eventId });
        return statuses.ToArray();
    }
}
