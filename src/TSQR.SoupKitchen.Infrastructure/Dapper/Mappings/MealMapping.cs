namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class MealMapping : ISqlEntityMapping<Meal>
{
    public string TableName => "Meals";

    public string InsertSql =>
        "INSERT INTO Meals (EventId, Name, Description, Category, QuantityNeeded, QuantityPrepared, CommunityId) VALUES (@EventId, @Name, @Description, @Category, @QuantityNeeded, @QuantityPrepared, @CommunityId) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, EventId, Name, Description, Category, QuantityNeeded, QuantityPrepared, CommunityId,
                 xmin::text::bigint AS RowVersion
            FROM Meals
           WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Meals
             SET Name = @Name,
                 Description = @Description,
                 Category = @Category,
                 QuantityNeeded = @QuantityNeeded,
                 QuantityPrepared = @QuantityPrepared,
                 CommunityId = @CommunityId
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion
         RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Meals
             SET DeletedAt = NOW(),
                 DeletedBy = @DeletedBy
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion";

    public async Task<Meal?> GetByIdAsync(ISqlConnection db, int id)
    {
        var entity = await db.QuerySingleOrDefaultAsync<Meal>(GetByIdSql, new { Id = id });
        entity?.SetAssignedId(new MealId(id));
        return entity;
    }

    public long GetRowVersion(ISqlConnection db, int id) =>
        db.ExecuteScalar<long>(
            $"SELECT xmin::text::bigint FROM {TableName} WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Meal entity) => new
    {
        entity.EventId,
        entity.Name,
        entity.Description,
        Category = (int)entity.Category,
        entity.QuantityNeeded,
        entity.QuantityPrepared,
        entity.CommunityId
    };

    public object ToUpdateParameters(Meal entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.Description,
        Category = (int)entity.Category,
        entity.QuantityNeeded,
        entity.QuantityPrepared,
        entity.CommunityId,
        entity.RowVersion
    };

    public object ToDeleteParameters(Meal entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy
    };
}
