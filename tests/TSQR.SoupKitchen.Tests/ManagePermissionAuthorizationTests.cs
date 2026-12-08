using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;
using TSQR.SoupKitchen.WebApi.Controllers;

namespace TSQR.SoupKitchen.Tests;

public sealed class ManagePermissionAuthorizationTests
{
    private static readonly Assembly WebApi = typeof(CommunityControllerBase).Assembly;

    public static TheoryData<Type> CommandControllers => new()
    {
        typeof(EventsCommandController),
        typeof(GuestsCommandController),
        typeof(MealsCommandController),
        typeof(DonationsCommandController),
        typeof(VolunteersCommandController)
    };

    public static TheoryData<Type> ReadControllers => new()
    {
        typeof(EventsController),
        typeof(MealsReadController),
        typeof(DonationsReadController),
        typeof(VolunteersReadController),
        typeof(DashboardController)
    };

    private static List<Type> AllControllers() =>
        WebApi.GetTypes()
            .Where(t => t is { IsAbstract: false, IsPublic: true } && typeof(ControllerBase).IsAssignableFrom(t))
            .ToList();

    private static IEnumerable<MethodInfo> Actions<TVerb>(Type controller) where TVerb : Attribute =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<TVerb>().Any());

    private static List<AuthorizeAttribute> Effective(Type controller, MethodInfo action) =>
        controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(action.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            .ToList();

    private static bool RequiresManage(Type controller, MethodInfo action) =>
        Effective(controller, action).Any(a => a.Policy == Permissions.SoupKitchenManage);

    [Theory]
    [MemberData(nameof(CommandControllers))]
    public void EveryPostActionOfCommandController_RequiresManagePermission(Type controller)
    {
        var actions = Actions<HttpPostAttribute>(controller).ToList();

        Assert.NotEmpty(actions);
        foreach (var action in actions)
            Assert.True(RequiresManage(controller, action), $"{controller.Name}.{action.Name} lacks the manage policy");
    }

    [Fact]
    public void EveryPostActionInTheAssembly_RequiresManagePermission()
    {
        var missing = AllControllers()
            .SelectMany(c => Actions<HttpPostAttribute>(c).Select(a => (Controller: c, Action: a)))
            .Where(x => !RequiresManage(x.Controller, x.Action))
            .Select(x => $"{x.Controller.Name}.{x.Action.Name}")
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void GuestList_RequiresManagePermission()
    {
        var action = typeof(GuestsReadController).GetMethod(nameof(GuestsReadController.GetGuests))!;

        Assert.True(RequiresManage(typeof(GuestsReadController), action));
    }

    [Theory]
    [MemberData(nameof(ReadControllers))]
    public void CommunityReads_DoNotRequireManagePermission(Type controller)
    {
        var actions = Actions<HttpGetAttribute>(controller).ToList();

        Assert.NotEmpty(actions);
        foreach (var action in actions)
            Assert.False(RequiresManage(controller, action), $"{controller.Name}.{action.Name} requires the manage policy");
    }

    [Fact]
    public void EveryController_KeepsPlainAuthorizeAndNeverAllowsAnonymous()
    {
        foreach (var controller in AllControllers().Where(c => c != typeof(ControllerBase)))
        {
            var attributes = controller.GetCustomAttributes(inherit: true);
            Assert.Contains(attributes, a => a is AuthorizeAttribute { Policy: null, Roles: null, AuthenticationSchemes: null });
            Assert.DoesNotContain(attributes, a => a is AllowAnonymousAttribute);
            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                Assert.Empty(action.GetCustomAttributes<AllowAnonymousAttribute>());
        }
    }
}
