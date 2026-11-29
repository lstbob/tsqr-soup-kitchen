using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;
using TSQR.SoupKitchen.WebApi.Controllers;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

internal sealed class SoupKitchenApiFactory(string connectionString, RowVersionBumpSwitch bump)
    : WebApplicationFactory<CommunityControllerBase>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(PermissionProbeController).Assembly);
            services.AddSingleton(bump);
            services.RemoveAll<IRepository<Event, EventId>>();
            services.AddScoped<IRepository<Event, EventId>>(sp =>
                new RowVersionBumpingEventRepository(
                    ActivatorUtilities.CreateInstance<EventRepository>(sp),
                    sp.GetRequiredService<RowVersionBumpSwitch>(),
                    connectionString));
        });
    }
}
