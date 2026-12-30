using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

namespace TSQR.SoupKitchen.Tests;

public sealed class EventRepositoryConcurrencyTests
{
    [Fact]
    public void Update_WhenEventRowVersionIsStale_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { ScalarLongResult = 0 };
        var repository = NewRepository(connection);
        var eventAggregate = NewEvent();

        var exception = Assert.Throws<ConcurrencyConflictException>(
            () => repository.Update(eventAggregate));

        Assert.Equal("Events", exception.EntityName);
    }

    [Fact]
    public void Update_WhenEventRowVersionMatches_RefreshesVersion()
    {
        var connection = new FakeSqlConnection { ScalarLongResult = 99 };
        var repository = NewRepository(connection);
        var eventAggregate = NewEvent();

        repository.Update(eventAggregate);

        Assert.Equal(99, eventAggregate.RowVersion);
    }

    [Fact]
    public void Delete_WhenEventRowVersionIsStale_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { ExecuteResult = 0 };
        var repository = NewRepository(connection);
        var eventAggregate = NewEvent();

        var exception = Assert.Throws<ConcurrencyConflictException>(
            () => repository.Delete(eventAggregate));

        Assert.Equal("Events", exception.EntityName);
        Assert.Equal(1, connection.ExecuteCalls);
    }

    [Fact]
    public void Delete_SoftDeletesDonationsOfTheEvent()
    {
        var connection = new FakeSqlConnection();
        var repository = NewRepository(connection);

        repository.Delete(NewEvent());

        var statement = Assert.Single(
            connection.ExecutedSql,
            sql => sql.Contains("UPDATE Donations SET DeletedAt = NOW()", StringComparison.Ordinal));
        Assert.Contains("WHERE EventId = @EventId", statement);
    }

    [Fact]
    public void Delete_SoftDeletesVolunteersOfEvent()
    {
        var connection = new FakeSqlConnection();
        var repository = NewRepository(connection);

        repository.Delete(NewEvent());

        var statement = Assert.Single(
            connection.ExecutedSql,
            sql => sql.Contains("UPDATE Volunteers SET DeletedAt = NOW()", StringComparison.Ordinal));
        Assert.Contains("WHERE EventId = @EventId", statement);
    }

    private static EventRepository NewRepository(ISqlConnection connection) =>
        new(
            new FakeSqlUnitOfWork(connection),
            new EventMapping(),
            new MealMapping(),
            new GuestMapping());

    private static Event NewEvent()
    {
        var result = Event.Create(
            "Dinner",
            "Description",
            DateTime.UtcNow.AddDays(1),
            "Hall",
            50,
            4);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new EventId(5));
        result.Value.SetRowVersion(42);
        return result.Value;
    }

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeSqlConnection : ISqlConnection
    {
        public long ScalarLongResult { get; set; }
        public int ExecuteResult { get; set; } = 1;
        public int ExecuteCalls { get; private set; }
        public List<string> ExecutedSql { get; } = [];

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(Enumerable.Empty<T>());

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(default(T?));

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult((T)(object)ScalarLongResult);

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(ExecuteResult);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) =>
            (T)(object)ScalarLongResult;

        public int Execute(string sql, object? parameters = null)
        {
            ExecuteCalls++;
            ExecutedSql.Add(sql);
            return ExecuteResult;
        }

        public void Dispose() { }
    }
}
