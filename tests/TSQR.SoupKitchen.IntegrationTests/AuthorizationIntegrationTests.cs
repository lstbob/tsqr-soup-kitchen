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
}
