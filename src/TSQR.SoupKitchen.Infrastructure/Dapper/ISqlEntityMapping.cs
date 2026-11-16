namespace TSQR.SoupKitchen.Infrastructure.Dapper;

public interface ISqlEntityMapping
{
    string TableName { get; }
    string GetByIdSql { get; }
    string UpdateSql { get; }
    string DeleteSql { get; }

    long GetRowVersion(ISqlConnection db, int id);
}

public interface ISqlEntityMapping<TEntity> : ISqlEntityMapping
{
    string InsertSql { get; }

    Task<TEntity?> GetByIdAsync(ISqlConnection db, int id);
    object ToInsertParameters(TEntity entity);
    object ToUpdateParameters(TEntity entity);
    object ToDeleteParameters(TEntity entity, string? deletedBy);
}
