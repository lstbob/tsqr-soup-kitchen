using System.Net;
using System.Net.Http.Json;
using TSQR.Common.Authorization;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class AuthorizationIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string ProbeRoute = "/api/test-probe/permission";

    public static TheoryData<string> ReadRoutes => new()
    {
        "/api/events",
        "/api/meals",
        "/api/volunteers",
        "/api/donations",
        "/api/guests",
        "/api/dashboard/stats"
    };

    [Theory]
    [MemberData(nameof(ReadRoutes))]
    public async Task NoToken_Returns401(string route)
    {
        using var client = Fixture.CreateAnonymousClient();

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ReadRoutes))]
    public async Task TokenWithoutCommunityClaim_Returns403(string route)
    {
        using var client = Fixture.CreateClient(communityId: null);

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TokenWithoutCommunityClaim_OnCreateEvent_Returns403()
    {
        using var client = Fixture.CreateClient(communityId: null);

        var response = await client.PostAsJsonAsync(
            "/api/events",
            new CreateEventRequest("Rejected", "No tenant", FutureEventDate(), "Town hall", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TokenWithoutPermission_OnProbe_Returns403()
    {
        using var client = Fixture.CreateClient(SoupKitchenApiFixture.NextCommunityId());

        var response = await client.GetAsync(ProbeRoute);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TokenWithPermission_OnProbe_Returns200()
    {
        using var client = Fixture.CreateClient(
            SoupKitchenApiFixture.NextCommunityId(),
            [Permissions.ToolsManage]);

        var response = await client.GetAsync(ProbeRoute);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TokenWithWrongAudience_Returns401()
    {
        using var client = Fixture.CreateClient(
            SoupKitchenApiFixture.NextCommunityId(),
            audience: "tsqr-tool-library");

        var response = await client.GetAsync("/api/events");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<string, string> WriteRoutes => new()
    {
        { "POST", "/api/events" },
        { "POST", "/api/events/update" },
        { "POST", "/api/events/1/activate" },
        { "POST", "/api/events/1/complete" },
        { "POST", "/api/events/1/cancel" },
        { "POST", "/api/guests" },
        { "POST", "/api/guests/1/confirm" },
        { "POST", "/api/guests/1/cancel" },
        { "POST", "/api/meals" },
        { "POST", "/api/donations" },
        { "POST", "/api/donations/1/quantity" },
        { "POST", "/api/volunteers" },
        { "POST", "/api/volunteers/1/confirm" },
        { "POST", "/api/volunteers/1/cancel" },
        { "GET", "/api/guests" }
    };

    public static TheoryData<string> MemberReadRoutes => new()
    {
        "/api/events",
        "/api/meals",
        "/api/volunteers",
        "/api/donations",
        "/api/dashboard/stats"
    };

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string route) =>
        method == "GET"
            ? client.GetAsync(route)
            : client.PostAsJsonAsync(route, new { });

    [Theory]
    [MemberData(nameof(WriteRoutes))]
    public async Task MemberWithoutManagePermission_OnWriteOrGuestList_Returns403(string method, string route)
    {
        using var client = Fixture.CreateClient(SoupKitchenApiFixture.NextCommunityId());

        var response = await SendAsync(client, method, route);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(MemberReadRoutes))]
    public async Task MemberWithoutManagePermission_OnCommunityRead_Returns200(string route)
    {
        using var client = Fixture.CreateClient(SoupKitchenApiFixture.NextCommunityId());

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Manager_CreatesEventAndListsGuests_Returns200()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());

        var create = await client.PostAsJsonAsync(
            "/api/events",
            new CreateEventRequest("Managed", "Manager event", FutureEventDate(), "Town hall", null));
        var guests = await client.GetAsync("/api/guests");

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, guests.StatusCode);
    }

    [Fact]
    public async Task ManagerWithoutCommunityClaim_OnCreateEventAndGuestList_Returns403()
    {
        using var client = Fixture.CreateManagerClient(communityId: null);

        var create = await client.PostAsJsonAsync(
            "/api/events",
            new CreateEventRequest("Rejected", "No tenant", FutureEventDate(), "Town hall", null));
        var guests = await client.GetAsync("/api/guests");

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, guests.StatusCode);
    }
}
