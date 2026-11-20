using Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetVolunteersQuery(int CommunityId, int? EventId, int? Role, int Page, int PageSize);

public sealed class GetVolunteersHandler(ISqlUnitOfWork uow)
    : IInteractor<GetVolunteersQuery, PagedResult<VolunteerListItem>>
{
    public async Task<PagedResult<VolunteerListItem>> ExecuteAsync(GetVolunteersQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var filter = new QueryFilterBuilder()
            .AddRaw("v.DeletedAt IS NULL")
            .Add("v.CommunityId = @CommunityId", "CommunityId", request.CommunityId)
            .Add("v.EventId = @EventId", "EventId", request.EventId)
            .Add("v.Role = @Role", "Role", request.Role)
            .Build();
        filter.Parameters.Add("PageSize", pageSize);
        filter.Parameters.Add("Offset", offset);

        var connection = uow.Connection;

        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Volunteers v JOIN Events e ON e.Id = v.EventId AND e.CommunityId = @CommunityId {filter.Where}",
            filter.Parameters);

        var sql = $@"
            SELECT v.Id, v.EventId, e.Name AS EventName, v.MemberId,
                   CONCAT('Member #', v.MemberId) AS MemberName,
                   v.Role,
                   CASE v.Role WHEN 1 THEN 'Cook' WHEN 2 THEN 'Server' WHEN 3 THEN 'Cleaner' WHEN 4 THEN 'Organizer' WHEN 5 THEN 'Driver' WHEN 6 THEN 'Other' END AS RoleName,
                   v.Status,
                   CASE v.Status WHEN 1 THEN 'Pending' WHEN 2 THEN 'Confirmed' WHEN 3 THEN 'Cancelled' END AS StatusName,
                   v.HoursScheduled
            FROM Volunteers v
            JOIN Events e ON e.Id = v.EventId AND e.CommunityId = @CommunityId
            {filter.Where}
            ORDER BY v.Id
            LIMIT @PageSize OFFSET @Offset";
        var items = (await connection.QueryAsync<VolunteerListItem>(sql, filter.Parameters)).AsList();

        return new PagedResult<VolunteerListItem>(items, totalCount, page, pageSize);
    }
}
