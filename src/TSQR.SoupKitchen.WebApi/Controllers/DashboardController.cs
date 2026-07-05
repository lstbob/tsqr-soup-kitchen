using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/dashboard")]
public sealed class DashboardController(
    IInteractor<GetDashboardStatsQuery, DashboardStats> getStats
) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<DashboardStats> GetStats()
    {
        return await getStats.ExecuteAsync(new GetDashboardStatsQuery());
    }
}
