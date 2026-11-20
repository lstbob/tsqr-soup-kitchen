using Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetDonationsQuery(int CommunityId, int? EventId, int Page, int PageSize);

public sealed class GetDonationsHandler(ISqlUnitOfWork uow)
    : IInteractor<GetDonationsQuery, PagedResult<DonationListItem>>
{
    public async Task<PagedResult<DonationListItem>> ExecuteAsync(GetDonationsQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var filter = new QueryFilterBuilder()
            .AddRaw("d.DeletedAt IS NULL")
            .Add("d.CommunityId = @CommunityId", "CommunityId", request.CommunityId)
            .Add("d.EventId = @EventId", "EventId", request.EventId)
            .Build();
        filter.Parameters.Add("PageSize", pageSize);
        filter.Parameters.Add("Offset", offset);

        var connection = uow.Connection;

        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Donations d JOIN Events e ON e.Id = d.EventId AND e.CommunityId = @CommunityId {filter.Where}",
            filter.Parameters);

        var sql = $@"
            SELECT d.Id, d.EventId, e.Name AS EventName, d.DonorName, d.Item, d.Quantity, d.DonationDate, d.Notes
            FROM Donations d
            JOIN Events e ON e.Id = d.EventId AND e.CommunityId = @CommunityId
            {filter.Where}
            ORDER BY d.DonationDate DESC
            LIMIT @PageSize OFFSET @Offset";
        var items = (await connection.QueryAsync<DonationListItem>(sql, filter.Parameters)).AsList();

        return new PagedResult<DonationListItem>(items, totalCount, page, pageSize);
    }
}
