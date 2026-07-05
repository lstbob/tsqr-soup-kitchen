using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetDashboardStatsQuery;

public sealed class GetDashboardStatsHandler(IDashboardQueries dashboardQueries)
    : IInteractor<GetDashboardStatsQuery, DashboardStats>
{
    public async Task<DashboardStats> ExecuteAsync(GetDashboardStatsQuery request, CancellationToken ct)
    {
        var data = await dashboardQueries.GetStatsAsync(ct);
        return new DashboardStats(data.TotalEvents, data.UpcomingEvents, data.TotalVolunteers, data.TotalDonations, data.TotalGuests);
    }
}
