using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

namespace TSQR.SoupKitchen.Tests;

public sealed class DonationRepositoryConcurrencyTests
{
    [Fact]
    public void Update_WhenDonationRowVersionIsStale_ThrowsConcurrencyConflict()
    {
        var repository = NewRepository(new FakeSqlConnection { ScalarLongResult = 0 });

        var exception = Assert.Throws<ConcurrencyConflictException>(() => repository.Update(NewDonation()));

        Assert.Equal("Donations", exception.EntityName);
    }

    [Fact]
    public void Update_WhenDonationRowVersionMatches_RefreshesVersion()
    {
        var repository = NewRepository(new FakeSqlConnection { ScalarLongResult = 99 });
        var donation = NewDonation();

        repository.Update(donation);

        Assert.Equal(99, donation.RowVersion);
    }

    private static DonationRepository NewRepository(ISqlConnection connection) =>
        new(new FakeSqlUnitOfWork(connection), new DonationMapping());

    private static Donation NewDonation()
    {
        var result = Donation.Create(5, "Grace", "Bread", 6, null, 4);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new DonationId(31));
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

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(Enumerable.Empty<T>());

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(default(T?));

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult((T)(object)ScalarLongResult);

        public Task<int> ExecuteAsync(string sql, object? parameters = null) => Task.FromResult(1);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) => (T)(object)ScalarLongResult;

        public int Execute(string sql, object? parameters = null) => 1;

        public void Dispose() { }
    }
}
