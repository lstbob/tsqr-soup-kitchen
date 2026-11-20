using Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetGuestsQuery(int CommunityId, int? EventId, int Page, int PageSize);

public sealed class GetGuestsHandler(ISqlUnitOfWork uow)
    : IInteractor<GetGuestsQuery, PagedResult<GuestListItem>>
{
    public async Task<PagedResult<GuestListItem>> ExecuteAsync(GetGuestsQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var filter = new QueryFilterBuilder()
            .AddRaw("g.DeletedAt IS NULL")
            .Add("g.CommunityId = @CommunityId", "CommunityId", request.CommunityId)
            .Add("g.EventId = @EventId", "EventId", request.EventId)
            .Build();
        filter.Parameters.Add("PageSize", pageSize);
        filter.Parameters.Add("Offset", offset);

        var connection = uow.Connection;

        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Guests g JOIN Events e ON e.Id = g.EventId AND e.CommunityId = @CommunityId {filter.Where}",
            filter.Parameters);

        var sql = $@"
            SELECT g.Id, g.EventId, e.Name AS EventName, g.Name, g.ContactInfo, g.GuestCount, g.Status,
                   CASE g.Status WHEN 1 THEN 'Pending' WHEN 2 THEN 'Confirmed' WHEN 3 THEN 'Cancelled' END AS StatusName
            FROM Guests g
            JOIN Events e ON e.Id = g.EventId AND e.CommunityId = @CommunityId
            {filter.Where}
            ORDER BY g.RegisteredAt DESC
            LIMIT @PageSize OFFSET @Offset";
        var items = (await connection.QueryAsync<GuestListItem>(sql, filter.Parameters)).AsList();

        return new PagedResult<GuestListItem>(items, totalCount, page, pageSize);
    }
}
