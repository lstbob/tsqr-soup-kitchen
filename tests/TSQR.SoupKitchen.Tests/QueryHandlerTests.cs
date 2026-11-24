using Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper;
using TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.Tests;

public sealed class QueryHandlerTests
{
    [Fact]
    public async Task GetMeals_AppliesCommunityFiltersAndPaging()
    {
        var meal = new MealListItem(
            1, 5, "Community Dinner", "Soup", "Warm soup", 1, "Soup", 40, 20);
        var connection = new FakeSqlConnection { Rows = new[] { meal } };
        connection.ScalarResults.Enqueue(1);
        var handler = new GetMealsHandler(new FakeSqlUnitOfWork(connection));

        var result = await handler.ExecuteAsync(new GetMealsQuery(3, 5, 1, 2, 10), default);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Same(meal, Assert.Single(result.Items));

        var countCall = connection.Calls[0];
        var dataCall = connection.Calls[1];
        Assert.Contains("m.CommunityId = @CommunityId", countCall.Sql);
        Assert.Contains("m.EventId = @EventId", countCall.Sql);
        Assert.Contains("m.Category = @Category", countCall.Sql);
        Assert.Contains("JOIN Events e ON e.Id = m.EventId AND e.CommunityId = @CommunityId", dataCall.Sql);
        Assert.Contains("LIMIT @PageSize OFFSET @Offset", dataCall.Sql);
        Assert.Equal(3, ReadParameter<int>(dataCall.Parameters!, "CommunityId"));
        Assert.Equal(5, ReadParameter<int?>(dataCall.Parameters!, "EventId"));
        Assert.Equal(1, ReadParameter<int?>(dataCall.Parameters!, "Category"));
        Assert.Equal(10, ReadParameter<int?>(dataCall.Parameters!, "PageSize"));
        Assert.Equal(10, ReadParameter<int?>(dataCall.Parameters!, "Offset"));
    }

    [Fact]
    public async Task GetMeals_NormalizesInvalidPagingAndOmitsEmptyFilters()
    {
        var connection = new FakeSqlConnection { Rows = Array.Empty<MealListItem>() };
        connection.ScalarResults.Enqueue(0);
        var handler = new GetMealsHandler(new FakeSqlUnitOfWork(connection));

        var result = await handler.ExecuteAsync(new GetMealsQuery(3, null, null, -3, 500), default);

        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Contains("WHERE m.DeletedAt IS NULL AND m.CommunityId = @CommunityId", connection.Calls[0].Sql);
        Assert.Equal(3, ReadParameter<int>(connection.Calls[0].Parameters!, "CommunityId"));
        Assert.Equal(100, ReadParameter<int?>(connection.Calls[1].Parameters!, "PageSize"));
        Assert.Equal(0, ReadParameter<int?>(connection.Calls[1].Parameters!, "Offset"));
    }

    [Fact]
    public async Task GetVolunteers_AppliesCommunityAndRoleFilters()
    {
        var volunteer = new VolunteerListItem(
            2, 5, "Community Dinner", 9, "Member #9", 1, "Cook",
            2, "Confirmed", 4.5m);
        var connection = new FakeSqlConnection { Rows = new[] { volunteer } };
        connection.ScalarResults.Enqueue(1);
        var handler = new GetVolunteersHandler(new FakeSqlUnitOfWork(connection));

        var result = await handler.ExecuteAsync(new GetVolunteersQuery(3, 5, 1, 1, 20), default);

        Assert.Same(volunteer, Assert.Single(result.Items));
        Assert.Contains("v.CommunityId = @CommunityId", connection.Calls[0].Sql);
        Assert.Contains("v.EventId = @EventId", connection.Calls[0].Sql);
        Assert.Contains("v.Role = @Role", connection.Calls[0].Sql);
        Assert.Equal(3, ReadParameter<int>(connection.Calls[0].Parameters!, "CommunityId"));
        Assert.Equal(5, ReadParameter<int?>(connection.Calls[0].Parameters!, "EventId"));
        Assert.Equal(1, ReadParameter<int?>(connection.Calls[0].Parameters!, "Role"));
    }

    [Fact]
    public async Task GetEvents_AppliesCommunityFilterAndReturnsDetail()
    {
        var item = new EventListItem(
            3, "Community Dinner", "Monthly meal", DateTime.UtcNow,
            "Main Hall", 2, "Active", 60, 30, 5, 4);
        var detail = new EventDetail(
            3, "Community Dinner", "Monthly meal", DateTime.UtcNow,
            "Main Hall", 2, "Active", 60, 30, 5, 4);
        var listConnection = new FakeSqlConnection { Rows = new[] { item } };
        listConnection.ScalarResults.Enqueue(1);
        var detailConnection = new FakeSqlConnection { SingleResult = detail };

        var listed = await new GetEventsHandler(new FakeSqlUnitOfWork(listConnection))
            .ExecuteAsync(new GetEventsQuery(3, 2, 1, 20), default);
        var found = await new GetEventByIdHandler(new FakeSqlUnitOfWork(detailConnection))
            .ExecuteAsync(new GetEventByIdQuery(3, 3), default);

        Assert.Same(item, Assert.Single(listed.Items));
        Assert.Contains("e.CommunityId = @CommunityId", listConnection.Calls[0].Sql);
        Assert.Contains("e.Status = @Status", listConnection.Calls[0].Sql);
        Assert.Equal(3, ReadParameter<int>(listConnection.Calls[0].Parameters!, "CommunityId"));
        Assert.Equal(2, ReadParameter<int?>(listConnection.Calls[0].Parameters!, "Status"));
        Assert.Same(detail, found);
        Assert.Contains(
            "WHERE e.Id = @Id AND e.CommunityId = @CommunityId",
            detailConnection.LastCall.Sql);
        Assert.Equal(3, ReadParameter<int>(detailConnection.LastCall.Parameters!, "CommunityId"));
        Assert.Equal(3, ReadParameter<int?>(detailConnection.LastCall.Parameters!, "Id"));

        foreach (var sql in new[]
        {
            listConnection.Calls[1].Sql,
            detailConnection.LastCall.Sql,
        })
        {
            Assert.Contains("::int AS TotalGuests", sql);
            Assert.Contains("::int AS TotalMeals", sql);
            Assert.Contains("::int AS TotalVolunteers", sql);
            Assert.Contains("g.CommunityId = @CommunityId", sql);
            Assert.Contains("g.Status <> 3", sql);
            Assert.Contains("m.CommunityId = @CommunityId", sql);
            Assert.Contains("v.CommunityId = @CommunityId", sql);
        }
    }

    [Fact]
    public async Task GetGuestsAndDonations_ApplyCommunityAndEventFilters()
    {
        var guest = new GuestListItem(
            4, 5, "Community Dinner", "Ada", "ada@example.com", 2, 2, "Confirmed");
        var donation = new DonationListItem(
            5, 5, "Community Dinner", "Ada", "Bread", 10, DateTime.UtcNow, null);
        var guestConnection = new FakeSqlConnection { Rows = new[] { guest } };
        var donationConnection = new FakeSqlConnection { Rows = new[] { donation } };
        guestConnection.ScalarResults.Enqueue(1);
        donationConnection.ScalarResults.Enqueue(1);

        var guests = await new GetGuestsHandler(new FakeSqlUnitOfWork(guestConnection))
            .ExecuteAsync(new GetGuestsQuery(3, 5, 1, 20), default);
        var donations = await new GetDonationsHandler(new FakeSqlUnitOfWork(donationConnection))
            .ExecuteAsync(new GetDonationsQuery(3, 5, 1, 20), default);

        Assert.Same(guest, Assert.Single(guests.Items));
        Assert.Same(donation, Assert.Single(donations.Items));
        Assert.Contains("g.CommunityId = @CommunityId", guestConnection.Calls[0].Sql);
        Assert.Contains("g.EventId = @EventId", guestConnection.Calls[0].Sql);
        Assert.Contains("d.CommunityId = @CommunityId", donationConnection.Calls[0].Sql);
        Assert.Contains("d.EventId = @EventId", donationConnection.Calls[0].Sql);
        Assert.Equal(3, ReadParameter<int>(guestConnection.Calls[0].Parameters!, "CommunityId"));
        Assert.Equal(5, ReadParameter<int?>(guestConnection.Calls[0].Parameters!, "EventId"));
        Assert.Equal(3, ReadParameter<int>(donationConnection.Calls[0].Parameters!, "CommunityId"));
        Assert.Equal(5, ReadParameter<int?>(donationConnection.Calls[0].Parameters!, "EventId"));
    }

    [Fact]
    public async Task DashboardQueries_ScopesEveryCountToCommunity()
    {
        var connection = new FakeSqlConnection();
        foreach (var value in new[] { 12, 3, 8, 21, 47 })
            connection.ScalarResults.Enqueue(value);

        var stats = await new DashboardQueries(new FakeSqlUnitOfWork(connection))
            .GetStatsAsync(3);

        Assert.Equal(12, stats.TotalEvents);
        Assert.Equal(3, stats.UpcomingEvents);
        Assert.Equal(8, stats.TotalVolunteers);
        Assert.Equal(21, stats.TotalDonations);
        Assert.Equal(47, stats.TotalGuests);
        Assert.Equal(5, connection.Calls.Count);
        Assert.All(connection.Calls, call =>
        {
            Assert.Contains("SELECT", call.Sql);
            Assert.Contains("DeletedAt IS NULL", call.Sql);
            Assert.Contains("CommunityId = @CommunityId", call.Sql);
            Assert.Equal(3, ReadParameter<int>(call.Parameters!, "CommunityId"));
        });

        var guestTotalCall = Assert.Single(
            connection.Calls,
            call => call.Sql.Contains("SUM(GuestCount)"));
        Assert.Contains("Status <> 3", guestTotalCall.Sql);
    }

    private static T? ReadParameter<T>(object parameters, string name) =>
        parameters is DynamicParameters dynamicParameters
            ? dynamicParameters.Get<T>(name)
            : (T?)parameters.GetType().GetProperty(name)!.GetValue(parameters);

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeSqlConnection : ISqlConnection
    {
        public Queue<int> ScalarResults { get; } = new();
        public object? Rows { get; init; }
        public object? SingleResult { get; init; }
        public List<Call> Calls { get; } = [];
        public Call LastCall => Calls[^1];

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null)
        {
            Calls.Add(new Call(sql, parameters));
            return Task.FromResult(
                Rows is IEnumerable<T> rows ? rows : Enumerable.Empty<T>());
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null)
        {
            Calls.Add(new Call(sql, parameters));
            return Task.FromResult(SingleResult is T value ? value : default);
        }

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null)
        {
            Calls.Add(new Call(sql, parameters));
            var value = ScalarResults.Count > 0 ? ScalarResults.Dequeue() : 0;
            return Task.FromResult((T)(object)value);
        }

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(0);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) => default!;

        public int Execute(string sql, object? parameters = null) => 0;

        public void Dispose() { }

        public sealed record Call(string Sql, object? Parameters);
    }
}
