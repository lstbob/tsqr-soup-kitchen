using Dapper;
using TSQR.SoupKitchen.Domain;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

public sealed class DashboardQueries(string connectionString) : IDashboardQueries
{
    public async Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var totalEvents = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Events");
        var upcomingEvents = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Events WHERE Status = 1 OR Status = 2");
        var totalVolunteers = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Volunteers");
        var totalDonations = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Donations");
        var totalGuests = await conn.ExecuteScalarAsync<int>("SELECT COALESCE(SUM(GuestCount), 0) FROM Guests");

        return new DashboardStatsData(totalEvents, upcomingEvents, totalVolunteers, totalDonations, totalGuests);
    }
}
