using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

namespace TSQR.SoupKitchen.Tests;

public sealed class EventLookupSqlTests
{
    [Fact]
    public async Task ExistsInCommunity_FiltersByCommunityAndSoftDelete()
    {
        var connection = new RecordingConnection();

        await new EventLookup(new FakeSqlUnitOfWork(connection)).ExistsInCommunityAsync(new EventId(5), 4);

        var sql = Assert.Single(connection.Sql);
        Assert.Contains("FROM Events", sql);
        Assert.Contains("CommunityId = @CommunityId", sql);
        Assert.Contains("DeletedAt IS NULL", sql);
        Assert.DoesNotContain("SELECT *", sql);
    }

    [Fact]
    public async Task ExistsInCommunity_NoRow_ReturnsFalse()
    {
        var lookup = new EventLookup(new FakeSqlUnitOfWork(new RecordingConnection()));

        var exists = await lookup.ExistsInCommunityAsync(new EventId(5), 4);

        Assert.False(exists);
    }

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class RecordingConnection : ISqlConnection
    {
        public List<string> Sql { get; } = [];

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult(Enumerable.Empty<T>());
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult(default(T?));
        }

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult(default(T)!);
        }

        public Task<int> ExecuteAsync(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult(0);
        }

        public IEnumerable<T> Query<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return [];
        }

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return default;
        }

        public T ExecuteScalar<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return default!;
        }

        public int Execute(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return 0;
        }

        public void Dispose() { }
    }
}
