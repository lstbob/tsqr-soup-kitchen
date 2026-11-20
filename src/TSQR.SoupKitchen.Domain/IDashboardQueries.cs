namespace TSQR.SoupKitchen.Domain;

public interface IDashboardQueries
{
    Task<DashboardStatsData> GetStatsAsync(int communityId, CancellationToken ct = default);
}

public record DashboardStatsData(
    int TotalEvents,
    int UpcomingEvents,
    int TotalVolunteers,
    int TotalDonations,
    int TotalGuests);
