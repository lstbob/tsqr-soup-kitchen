using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TSQR.SoupKitchen.WebApi.Controllers;

namespace TSQR.SoupKitchen.Tests;

public sealed class ReadEndpointAuthorizationTests
{
    [Theory]
    [InlineData(typeof(DashboardController))]
    [InlineData(typeof(EventsController))]
    [InlineData(typeof(MealsReadController))]
    [InlineData(typeof(GuestsReadController))]
    [InlineData(typeof(DonationsReadController))]
    [InlineData(typeof(VolunteersReadController))]
    public void ReadControllers_RequireAuthenticationAndCommunityContext(Type controllerType)
    {
        var attributes = controllerType.GetCustomAttributes(inherit: true);

        Assert.Contains(attributes, attribute => attribute is AuthorizeAttribute);
        Assert.DoesNotContain(attributes, attribute => attribute is AllowAnonymousAttribute);
        Assert.True(typeof(CommunityControllerBase).IsAssignableFrom(controllerType));
    }
}
