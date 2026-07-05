using Microsoft.Extensions.DependencyInjection;
using TSQR.SoupKitchen.Application.EventCommands;
using TSQR.SoupKitchen.Application.MealCommands;
using TSQR.SoupKitchen.Application.VolunteerCommands;
using TSQR.SoupKitchen.Application.DonationCommands;
using TSQR.SoupKitchen.Application.GuestCommands;

namespace TSQR.SoupKitchen.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddEventFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateEventCommand, Result<EventId>>, CreateEventCommandHandler>();
        services.AddScoped<IInteractor<UpdateEventCommand, Result>, UpdateEventCommandHandler>();
        return services;
    }

    public static IServiceCollection AddMealFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateMealCommand, Result<MealId>>, CreateMealCommandHandler>();
        return services;
    }

    public static IServiceCollection AddVolunteerFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateVolunteerCommand, Result<VolunteerId>>, CreateVolunteerCommandHandler>();
        return services;
    }

    public static IServiceCollection AddDonationFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateDonationCommand, Result<DonationId>>, CreateDonationCommandHandler>();
        return services;
    }

    public static IServiceCollection AddGuestFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateGuestCommand, Result<GuestId>>, CreateGuestCommandHandler>();
        return services;
    }

    public static IServiceCollection AddApplicationFeatures(this IServiceCollection services)
    {
        services.AddEventFeatures();
        services.AddMealFeatures();
        services.AddVolunteerFeatures();
        services.AddDonationFeatures();
        services.AddGuestFeatures();
        return services;
    }
}
