using Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetEventsQuery(int CommunityId, int? Status, int Page, int PageSize);

public record GetEventByIdQuery(int CommunityId, int Id);

public sealed class GetEventsHandler(ISqlUnitOfWork uow)
    : IInteractor<GetEventsQuery, PagedResult<EventListItem>>
{
    public async Task<PagedResult<EventListItem>> ExecuteAsync(GetEventsQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var filter = new QueryFilterBuilder()
            .AddRaw("e.DeletedAt IS NULL")
            .Add("e.CommunityId = @CommunityId", "CommunityId", request.CommunityId)
            .Add("e.Status = @Status", "Status", request.Status)
            .Build();
        filter.Parameters.Add("PageSize", pageSize);
        filter.Parameters.Add("Offset", offset);

        var connection = uow.Connection;

        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Events e {filter.Where}",
            filter.Parameters);

        var sql = $@"
            SELECT e.Id, e.Name, e.Description, e.EventDate, e.Location, e.Status,
                   CASE e.Status WHEN 1 THEN 'Planned' WHEN 2 THEN 'Active' WHEN 3 THEN 'Completed' WHEN 4 THEN 'Cancelled' END AS StatusName,
                   e.MaxGuests,
                   COALESCE((SELECT SUM(g.GuestCount) FROM Guests g WHERE g.EventId = e.Id AND g.CommunityId = @CommunityId AND g.DeletedAt IS NULL AND g.Status <> 3), 0)::int AS TotalGuests,
                   COALESCE((SELECT COUNT(*) FROM Meals m WHERE m.EventId = e.Id AND m.CommunityId = @CommunityId AND m.DeletedAt IS NULL), 0)::int AS TotalMeals,
                   COALESCE((SELECT COUNT(*) FROM Volunteers v WHERE v.EventId = e.Id AND v.CommunityId = @CommunityId AND v.DeletedAt IS NULL), 0)::int AS TotalVolunteers
            FROM Events e
            {filter.Where}
            ORDER BY e.EventDate DESC
            LIMIT @PageSize OFFSET @Offset";
        var items = (await connection.QueryAsync<EventListItem>(sql, filter.Parameters)).AsList();

        return new PagedResult<EventListItem>(items, totalCount, page, pageSize);
    }
}

public sealed class GetEventByIdHandler(ISqlUnitOfWork uow)
    : IInteractor<GetEventByIdQuery, EventDetail?>
{
    public async Task<EventDetail?> ExecuteAsync(GetEventByIdQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var sql = @"
            SELECT e.Id, e.Name, e.Description, e.EventDate, e.Location, e.Status,
                   CASE e.Status WHEN 1 THEN 'Planned' WHEN 2 THEN 'Active' WHEN 3 THEN 'Completed' WHEN 4 THEN 'Cancelled' END AS StatusName,
                   e.MaxGuests,
                   COALESCE((SELECT SUM(g.GuestCount) FROM Guests g WHERE g.EventId = e.Id AND g.CommunityId = @CommunityId AND g.DeletedAt IS NULL AND g.Status <> 3), 0)::int AS TotalGuests,
                   COALESCE((SELECT COUNT(*) FROM Meals m WHERE m.EventId = e.Id AND m.CommunityId = @CommunityId AND m.DeletedAt IS NULL), 0)::int AS TotalMeals,
                   COALESCE((SELECT COUNT(*) FROM Volunteers v WHERE v.EventId = e.Id AND v.CommunityId = @CommunityId AND v.DeletedAt IS NULL), 0)::int AS TotalVolunteers
            FROM Events e
            WHERE e.Id = @Id AND e.CommunityId = @CommunityId AND e.DeletedAt IS NULL";
        return await uow.Connection.QuerySingleOrDefaultAsync<EventDetail>(
            sql,
            new { request.Id, request.CommunityId });
    }
}
