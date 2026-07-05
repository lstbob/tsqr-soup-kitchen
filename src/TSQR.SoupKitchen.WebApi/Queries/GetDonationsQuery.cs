using Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetDonationsQuery(int? EventId, int Page, int PageSize);

public sealed class GetDonationsHandler(string connectionString)
    : IInteractor<GetDonationsQuery, PagedResult<DonationListItem>>
{
    public async Task<PagedResult<DonationListItem>> ExecuteAsync(GetDonationsQuery request, CancellationToken ct)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var where = request.EventId.HasValue ? "WHERE d.EventId = @EventId" : "";
        var countSql = $"SELECT COUNT(*) FROM Donations d {where}";
        var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { request.EventId }, commandTimeout: 30);

        var offset = (request.Page - 1) * request.PageSize;
        var sql = $@"
            SELECT d.Id, d.EventId, e.Name AS EventName, d.DonorName, d.Item, d.Quantity, d.DonationDate, d.Notes
            FROM Donations d
            JOIN Events e ON e.Id = d.EventId
            {where}
            ORDER BY d.DonationDate DESC
            LIMIT @PageSize OFFSET @Offset";
        var items = (await conn.QueryAsync<DonationListItem>(sql, new { request.EventId, PageSize = request.PageSize, Offset = offset }, commandTimeout: 30)).AsList();

        return new PagedResult<DonationListItem>(items, totalCount, request.Page, request.PageSize);
    }
}
