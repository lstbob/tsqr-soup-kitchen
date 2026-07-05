using Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetEventsQuery(int? Status, int Page, int PageSize);

public record GetEventByIdQuery(int Id);

public sealed class GetEventsHandler(string connectionString)
    : IInteractor<GetEventsQuery, PagedResult<EventListItem>>
{
    public async Task<PagedResult<EventListItem>> ExecuteAsync(GetEventsQuery request, CancellationToken ct)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var where = request.Status.HasValue ? "WHERE e.Status = @Status" : "";
        var countSql = $"SELECT COUNT(*) FROM Events e {where}";
        var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { request.Status }, commandTimeout: 30);

        var offset = (request.Page - 1) * request.PageSize;
        var sql = $@"
            SELECT e.Id, e.Name, e.Description, e.EventDate, e.Location, e.Status,
                   CASE e.Status WHEN 1 THEN 'Planned' WHEN 2 THEN 'Active' WHEN 3 THEN 'Completed' WHEN 4 THEN 'Cancelled' END AS StatusName,
                   e.MaxGuests,
                   COALESCE((SELECT SUM(g.GuestCount) FROM Guests g WHERE g.EventId = e.Id), 0) AS TotalGuests,
                   COALESCE((SELECT COUNT(*) FROM Meals m WHERE m.EventId = e.Id), 0) AS TotalMeals,
                   COALESCE((SELECT COUNT(*) FROM Volunteers v WHERE v.EventId = e.Id), 0) AS TotalVolunteers
            FROM Events e
            {where}
            ORDER BY e.EventDate DESC
            LIMIT @PageSize OFFSET @Offset";
        var items = (await conn.QueryAsync<EventListItem>(sql, new { request.Status, PageSize = request.PageSize, Offset = offset }, commandTimeout: 30)).AsList();

        return new PagedResult<EventListItem>(items, totalCount, request.Page, request.PageSize);
    }
}

public sealed class GetEventByIdHandler(string connectionString)
    : IInteractor<GetEventByIdQuery, EventDetail?>
{
    public async Task<EventDetail?> ExecuteAsync(GetEventByIdQuery request, CancellationToken ct)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var sql = @"
            SELECT e.Id, e.Name, e.Description, e.EventDate, e.Location, e.Status,
                   CASE e.Status WHEN 1 THEN 'Planned' WHEN 2 THEN 'Active' WHEN 3 THEN 'Completed' WHEN 4 THEN 'Cancelled' END AS StatusName,
                   e.MaxGuests,
                   COALESCE((SELECT SUM(g.GuestCount) FROM Guests g WHERE g.EventId = e.Id), 0) AS TotalGuests,
                   COALESCE((SELECT COUNT(*) FROM Meals m WHERE m.EventId = e.Id), 0) AS TotalMeals,
                   COALESCE((SELECT COUNT(*) FROM Volunteers v WHERE v.EventId = e.Id), 0) AS TotalVolunteers
            FROM Events e
            WHERE e.Id = @Id";
        return await conn.QueryFirstOrDefaultAsync<EventDetail>(sql, new { request.Id }, commandTimeout: 30);
    }
}
