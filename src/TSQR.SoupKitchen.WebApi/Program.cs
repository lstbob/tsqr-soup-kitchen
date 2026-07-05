using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using TSQR.SoupKitchen.Application;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Middleware;
using TSQR.SoupKitchen.WebApi.Queries;

TypeHandlerRegistrations.EnsureRegistered();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("JWT Key not configured.");
var jwtIssuer = jwtSection["Issuer"] ?? "tsqr-autheo";
var jwtAudience = jwtSection["Audience"] ?? "tsqr-services";

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero,
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

builder
    .Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var firstError = ctx.ModelState.FirstOrDefault(kvp => kvp.Value?.Errors.Count > 0);
            var error = firstError.Value?.Errors.FirstOrDefault();
            var code = firstError.Key;
            var message = error?.ErrorMessage ?? "Validation failed.";
            return new BadRequestObjectResult(new ErrorResponse(code, message));
        };
    });

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddScoped<ISqlUnitOfWork>(_ => new DapperUnitOfWork(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ISqlUnitOfWork>());

// Register mappings
builder.Services.AddSingleton<ISqlEntityMapping<Event>, EventMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Meal>, MealMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Volunteer>, VolunteerMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Donation>, DonationMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Guest>, GuestMapping>();

// Register repositories
builder.Services.AddScoped<IRepository<Event, EventId>, SqlRepository<Event, EventId>>();
builder.Services.AddScoped<IRepository<Meal, MealId>, SqlRepository<Meal, MealId>>();
builder.Services.AddScoped<IRepository<Volunteer, VolunteerId>, SqlRepository<Volunteer, VolunteerId>>();
builder.Services.AddScoped<IRepository<Donation, DonationId>, SqlRepository<Donation, DonationId>>();
builder.Services.AddScoped<IRepository<Guest, GuestId>, SqlRepository<Guest, GuestId>>();

builder.Services.AddSingleton<IDashboardQueries>(_ => new DashboardQueries(connectionString));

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

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
