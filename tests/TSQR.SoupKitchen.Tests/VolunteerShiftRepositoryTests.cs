using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

namespace TSQR.SoupKitchen.Tests;

public sealed class VolunteerShiftRepositoryTests
{
    [Fact]
    public async Task TryAddAsync_UsesOnConflictDoNothingOnActiveSignUpIndex()
    {
        var connection = new FakeSqlConnection { InsertedId = 7, ScalarLongResult = 42 };
        var repository = NewRepository(connection);
        var shift = NewShift();

        var added = await repository.TryAddAsync(shift);

        Assert.True(added);
        var sql = Assert.Single(
            connection.Sql, s => s.Contains("INSERT INTO Volunteers", StringComparison.Ordinal));
        Assert.Contains(
            "ON CONFLICT (EventId, MemberId) WHERE Status <> 3 AND DeletedAt IS NULL DO NOTHING", sql);
        Assert.Equal(7, shift.Id.Value);
        Assert.Equal(42, shift.RowVersion);
    }

    [Fact]
    public async Task TryAddAsync_NoIdReturned_ReturnsFalse()
    {
        var connection = new FakeSqlConnection { InsertedId = null };
        var repository = NewRepository(connection);

        var added = await repository.TryAddAsync(NewShift());

        Assert.False(added);
    }

    [Fact]
    public void Update_RowVersionMismatch_ThrowsConcurrencyConflictForVolunteers()
    {
        var repository = NewRepository(new FakeSqlConnection { ScalarLongResult = 0 });
        var shift = NewShift();
        shift.SetAssignedId(new VolunteerId(31));
        shift.SetRowVersion(42);

        var exception = Assert.Throws<ConcurrencyConflictException>(() => repository.Update(shift));

        Assert.Equal("Volunteers", exception.EntityName);
    }

    [Fact]
    public async Task HasActiveSignUpAsync_FiltersActiveNotDeletedAndCommunity()
    {
        var connection = new FakeSqlConnection();
        var repository = NewRepository(connection);

        var exists = await repository.HasActiveSignUpAsync(new EventId(5), 42, 4);

        Assert.False(exists);
        var sql = Assert.Single(connection.Sql);
        Assert.Contains("FROM Volunteers", sql);
        Assert.Contains("Status <> 3", sql);
        Assert.Contains("DeletedAt IS NULL", sql);
        Assert.Contains("CommunityId = @CommunityId", sql);
        Assert.DoesNotContain("SELECT *", sql);
    }

    private static VolunteerShiftRepository NewRepository(ISqlConnection connection) =>
        new(new FakeSqlUnitOfWork(connection), new VolunteerMapping());

    private static VolunteerShift NewShift()
    {
        var result = VolunteerShift.Create(5, 42, VolunteerRole.Cook, 2m, null, 4);
        Assert.True(result.IsSuccess);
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
        public int? InsertedId { get; set; }
        public List<string> Sql { get; } = [];

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult(Enumerable.Empty<T>());
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            if (sql.Contains("INSERT INTO", StringComparison.Ordinal))
                return Task.FromResult((T?)(object?)InsertedId);
            return Task.FromResult(default(T?));
        }

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult((T)(object)ScalarLongResult);
        }

        public Task<int> ExecuteAsync(string sql, object? parameters = null)
        {
            Sql.Add(sql);
            return Task.FromResult(1);
        }

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) =>
            (T)(object)ScalarLongResult;

        public int Execute(string sql, object? parameters = null) => 1;

        public void Dispose() { }
    }
}
