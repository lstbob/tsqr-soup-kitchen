using Dapper;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class MealMapping : ISqlEntityMapping<Meal>
{
    public string TableName => "Meals";
    public string InsertSql => "INSERT INTO Meals (EventId, Name, Description, Category, QuantityNeeded, QuantityPrepared) VALUES (@EventId, @Name, @Description, @Category, @QuantityNeeded, @QuantityPrepared) RETURNING Id";
    public string UpdateSql => "UPDATE Meals SET Name = @Name, Description = @Description, Category = @Category, QuantityNeeded = @QuantityNeeded, QuantityPrepared = @QuantityPrepared WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Meals WHERE Id = @Id";

    public async Task<Meal?> GetByIdAsync(ISqlConnection db, int id)
    {
        var sql = "SELECT * FROM Meals WHERE Id = @Id";
        return await db.QuerySingleOrDefaultAsync<Meal>(sql, new { Id = id });
    }

    public object ToInsertParameters(Meal entity) => new
    {
        entity.EventId,
        entity.Name,
        entity.Description,
        Category = (int)entity.Category,
        entity.QuantityNeeded,
        entity.QuantityPrepared
    };

    public object ToUpdateParameters(Meal entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.Description,
        Category = (int)entity.Category,
        entity.QuantityNeeded,
        entity.QuantityPrepared
    };
}
