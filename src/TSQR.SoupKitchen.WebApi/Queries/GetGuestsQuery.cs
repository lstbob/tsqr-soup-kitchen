using Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetGuestsQuery(int? EventId, int Page, int PageSize);

public sealed class GetGuestsHandler(string connectionString)
    : IInteractor<GetGuestsQuery, PagedResult<GuestListItem>>
{
    public async Task<PagedResult<GuestListItem>> ExecuteAsync(GetGuestsQuery request, CancellationToken ct)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var where = request.EventId.HasValue ? "WHERE g.EventId = @EventId" : "";
        var countSql = $"SELECT COUNT(*) FROM Guests g {where}";
        var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { request.EventId }, commandTimeout: 30);

        var offset = (request.Page - 1) * request.PageSize;
        var sql = $@"
            SELECT g.Id, g.EventId, e.Name AS EventName, g.Name, g.ContactInfo, g.GuestCount, g.Status,
                   CASE g.Status WHEN 1 THEN 'Pending' WHEN 2 THEN 'Confirmed' WHEN 3 THEN 'Cancelled' END AS StatusName
            FROM Guests g
            JOIN Events e ON e.Id = g.EventId
            {where}
            ORDER BY g.RegisteredAt DESC
            LIMIT @PageSize OFFSET @Offset";
        var items = (await conn.QueryAsync<GuestListItem>(sql, new { request.EventId, PageSize = request.PageSize, Offset = offset }, commandTimeout: 30)).AsList();

        return new PagedResult<GuestListItem>(items, totalCount, request.Page, request.PageSize);
    }
}
