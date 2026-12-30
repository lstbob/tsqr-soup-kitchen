using Microsoft.AspNetCore.Authorization;
using TSQR.Common.Events;
using TSQR.Common.WebApi;
using TSQR.SoupKitchen.Application;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

TypeHandlerRegistrations.EnsureRegistered();

var builder = WebApplication.CreateBuilder(args);

builder.AddTsqrApiDefaults(options =>
{
    options.ServiceName = "tsqr-soup-kitchen";
    options.ConfigureAuthorization = authorization =>
    {
        // Every soup-kitchen endpoint is tenant-scoped. A token without a
        // valid, server-issued community claim must not fall back to
        // community 1 or any other default.
        var communityPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context =>
            {
                var value = context.User.FindFirst("community_id")?.Value
                    ?? context.User.FindFirst("communityId")?.Value;
                return int.TryParse(value, out var communityId) && communityId > 0;
            })
            .Build();

        authorization.DefaultPolicy = communityPolicy;
        authorization.FallbackPolicy = communityPolicy;
    };
});

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddScoped<ISqlUnitOfWork>(_ => new DapperUnitOfWork(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ISqlUnitOfWork>());
builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

// Register mappings
builder.Services.AddSingleton<ISqlEntityMapping<Event>, EventMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Meal>, MealMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<VolunteerShift>, VolunteerMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Donation>, DonationMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Guest>, GuestMapping>();

// Register repositories
builder.Services.AddScoped<IRepository<Event, EventId>, EventRepository>();
builder.Services.AddScoped<IRepository<Donation, DonationId>, DonationRepository>();
builder.Services.AddScoped<IVolunteerShiftRepository, VolunteerShiftRepository>();
builder.Services.AddScoped<IEventLookup, EventLookup>();

builder.Services.AddScoped<IDashboardQueries, DashboardQueries>();

builder.Services.AddApplicationFeatures();

// Register query handlers
builder.Services.AddScoped<IInteractor<GetDashboardStatsQuery, DashboardStats>, GetDashboardStatsHandler>();
builder.Services.AddScoped<IInteractor<GetEventsQuery, PagedResult<EventListItem>>, GetEventsHandler>();
builder.Services.AddScoped<IInteractor<GetEventByIdQuery, EventDetail?>, GetEventByIdHandler>();
builder.Services.AddScoped<IInteractor<GetMealsQuery, PagedResult<MealListItem>>, GetMealsHandler>();
builder.Services.AddScoped<IInteractor<GetVolunteersQuery, PagedResult<VolunteerListItem>>, GetVolunteersHandler>();
builder.Services.AddScoped<IInteractor<GetDonationsQuery, PagedResult<DonationListItem>>, GetDonationsHandler>();
builder.Services.AddScoped<IInteractor<GetGuestsQuery, PagedResult<GuestListItem>>, GetGuestsHandler>();

var app = builder.Build();

app.UseTsqrApiDefaults();
app.Run();
