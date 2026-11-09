using TSQR.SoupKitchen.Domain;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

public sealed class DashboardQueries(ISqlUnitOfWork uow) : IDashboardQueries
{
    public async Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var connection = uow.Connection;

        var totalEvents = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Events");
        var upcomingEvents = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Events WHERE Status = 1 OR Status = 2");
        var totalVolunteers = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Volunteers");
        var totalDonations = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Donations");
        var totalGuests = await connection.ExecuteScalarAsync<int>("SELECT COALESCE(SUM(GuestCount), 0) FROM Guests");

        return new DashboardStatsData(totalEvents, upcomingEvents, totalVolunteers, totalDonations, totalGuests);
    }
}
