using Dapper;
using Npgsql;
using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

internal sealed class RowVersionBumpingEventRepository(
    IRepository<Event, EventId> inner,
    RowVersionBumpSwitch bump,
    string connectionString) : IRepository<Event, EventId>
{
    public IUnitOfWork UnitOfWork => inner.UnitOfWork;

    public async Task<Event?> GetByIdAsync(EventId id, CancellationToken cancellationToken = default)
    {
        var loaded = await inner.GetByIdAsync(id, cancellationToken);
        if (loaded is not null && bump.Armed)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await connection.ExecuteAsync("UPDATE Events SET Name = Name WHERE Id = @Id", new { Id = id.Value });
        }

        return loaded;
    }

    public Task AddAsync(Event entity, CancellationToken cancellationToken = default) =>
        inner.AddAsync(entity, cancellationToken);

    public void Update(Event entity) => inner.Update(entity);

    public void Delete(Event entity) => inner.Delete(entity);
}
