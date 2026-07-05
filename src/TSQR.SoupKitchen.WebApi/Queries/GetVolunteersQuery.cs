using Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetVolunteersQuery(int? EventId, int? Role, int Page, int PageSize);

public sealed class GetVolunteersHandler(string connectionString)
    : IInteractor<GetVolunteersQuery, PagedResult<VolunteerListItem>>
{
    public async Task<PagedResult<VolunteerListItem>> ExecuteAsync(GetVolunteersQuery request, CancellationToken ct)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var conditions = new List<string>();
        if (request.EventId.HasValue) conditions.Add("v.EventId = @EventId");
        if (request.Role.HasValue) conditions.Add("v.Role = @Role");
        var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

        var countSql = $"SELECT COUNT(*) FROM Volunteers v {where}";
        var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { request.EventId, request.Role }, commandTimeout: 30);

        var offset = (request.Page - 1) * request.PageSize;
        var sql = $@"
            SELECT v.Id, v.EventId, e.Name AS EventName, v.MemberId,
                   CONCAT('Member #', v.MemberId) AS MemberName,
                   v.Role,
                   CASE v.Role WHEN 1 THEN 'Cook' WHEN 2 THEN 'Server' WHEN 3 THEN 'Cleaner' WHEN 4 THEN 'Organizer' WHEN 5 THEN 'Driver' WHEN 6 THEN 'Other' END AS RoleName,
                   v.Status,
                   CASE v.Status WHEN 1 THEN 'Pending' WHEN 2 THEN 'Confirmed' WHEN 3 THEN 'Cancelled' END AS StatusName,
                   v.HoursScheduled
            FROM Volunteers v
            JOIN Events e ON e.Id = v.EventId
            {where}
            ORDER BY v.Id
            LIMIT @PageSize OFFSET @Offset";
        var items = (await conn.QueryAsync<VolunteerListItem>(sql, new { request.EventId, request.Role, PageSize = request.PageSize, Offset = offset }, commandTimeout: 30)).AsList();

        return new PagedResult<VolunteerListItem>(items, totalCount, request.Page, request.PageSize);
    }
}
