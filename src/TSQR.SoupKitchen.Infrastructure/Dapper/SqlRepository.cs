namespace TSQR.SoupKitchen.Infrastructure.Dapper;

public class SqlRepository<TEntity, TId>(ISqlUnitOfWork uow, ISqlEntityMapping<TEntity> mapping)
    : IRepository<TEntity, TId>
    where TEntity : Entity<TId>, IAggregateRoot
    where TId : ValueObject
{
    public IUnitOfWork UnitOfWork => uow;
    protected ISqlConnection Database => uow.Connection;

    public virtual async Task<TEntity?> GetByIdAsync(
        TId id,
        CancellationToken cancellationToken = default)
    {
        return await mapping.GetByIdAsync(uow.Connection, (int)((dynamic)id!).Value);
    }

    public virtual async Task AddAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        var db = uow.Connection;
        var id = await db.ExecuteScalarAsync<int>(
            mapping.InsertSql,
            mapping.ToInsertParameters(entity));
        entity.SetAssignedId((TId)Activator.CreateInstance(typeof(TId), [id])!);
        entity.SetRowVersion(mapping.GetRowVersion(db, id));
    }

    public virtual void Update(TEntity entity)
    {
        var db = uow.Connection;
        var newRowVersion = db.ExecuteScalar<long>(
            mapping.UpdateSql,
            mapping.ToUpdateParameters(entity));

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException(mapping.TableName);

        entity.SetRowVersion(newRowVersion);
    }

    public virtual void Delete(TEntity entity)
    {
        var db = uow.Connection;
        var affectedRows = db.Execute(
            mapping.DeleteSql,
            mapping.ToDeleteParameters(entity, "system"));

        if (affectedRows == 0)
            throw new ConcurrencyConflictException(mapping.TableName);
    }
}
