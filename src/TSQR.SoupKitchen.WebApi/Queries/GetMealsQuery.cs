using Dapper;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.WebApi.Queries;

public record GetMealsQuery(int? EventId, int? Category, int Page, int PageSize);

public sealed class GetMealsHandler(string connectionString)
    : IInteractor<GetMealsQuery, PagedResult<MealListItem>>
{
    public async Task<PagedResult<MealListItem>> ExecuteAsync(GetMealsQuery request, CancellationToken ct)
    {
        using var conn = new Npgsql.NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var conditions = new List<string>();
        if (request.EventId.HasValue) conditions.Add("m.EventId = @EventId");
        if (request.Category.HasValue) conditions.Add("m.Category = @Category");
        var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

        var countSql = $"SELECT COUNT(*) FROM Meals m {where}";
        var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { request.EventId, request.Category }, commandTimeout: 30);

        var offset = (request.Page - 1) * request.PageSize;
        var sql = $@"
            SELECT m.Id, m.EventId, e.Name AS EventName, m.Name, m.Description, m.Category,
                   CASE m.Category WHEN 1 THEN 'Soup' WHEN 2 THEN 'Main Dish' WHEN 3 THEN 'Side Dish' WHEN 4 THEN 'Dessert' WHEN 5 THEN 'Beverage' WHEN 6 THEN 'Bread' END AS CategoryName,
                   m.QuantityNeeded, m.QuantityPrepared
            FROM Meals m
            JOIN Events e ON e.Id = m.EventId
            {where}
            ORDER BY m.Name
            LIMIT @PageSize OFFSET @Offset";
        var items = (await conn.QueryAsync<MealListItem>(sql, new { request.EventId, request.Category, PageSize = request.PageSize, Offset = offset }, commandTimeout: 30)).AsList();

        return new PagedResult<MealListItem>(items, totalCount, request.Page, request.PageSize);
    }
}
