using Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetMealsQuery(int CommunityId, int? EventId, int? Category, int Page, int PageSize);

public sealed class GetMealsHandler(ISqlUnitOfWork uow)
    : IInteractor<GetMealsQuery, PagedResult<MealListItem>>
{
    public async Task<PagedResult<MealListItem>> ExecuteAsync(GetMealsQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var filter = new QueryFilterBuilder()
            .AddRaw("m.DeletedAt IS NULL")
            .Add("m.CommunityId = @CommunityId", "CommunityId", request.CommunityId)
            .Add("m.EventId = @EventId", "EventId", request.EventId)
            .Add("m.Category = @Category", "Category", request.Category)
            .Build();
        filter.Parameters.Add("PageSize", pageSize);
        filter.Parameters.Add("Offset", offset);

        var connection = uow.Connection;

        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Meals m JOIN Events e ON e.Id = m.EventId AND e.CommunityId = @CommunityId {filter.Where}",
            filter.Parameters);

        var sql = $@"
            SELECT m.Id, m.EventId, e.Name AS EventName, m.Name, m.Description, m.Category,
                   CASE m.Category WHEN 1 THEN 'Soup' WHEN 2 THEN 'Main Dish' WHEN 3 THEN 'Side Dish' WHEN 4 THEN 'Dessert' WHEN 5 THEN 'Beverage' WHEN 6 THEN 'Bread' END AS CategoryName,
                   m.QuantityNeeded, m.QuantityPrepared
            FROM Meals m
            JOIN Events e ON e.Id = m.EventId AND e.CommunityId = @CommunityId
            {filter.Where}
            ORDER BY m.Name
            LIMIT @PageSize OFFSET @Offset";
        var items = (await connection.QueryAsync<MealListItem>(sql, filter.Parameters)).AsList();

        return new PagedResult<MealListItem>(items, totalCount, page, pageSize);
    }
}
