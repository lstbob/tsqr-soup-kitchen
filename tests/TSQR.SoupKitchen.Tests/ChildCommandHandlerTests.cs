using TSQR.Common.Errors;
using TSQR.SoupKitchen.Application.DonationCommands;
using TSQR.SoupKitchen.Application.GuestCommands;
using TSQR.SoupKitchen.Application.MealCommands;
using TSQR.SoupKitchen.Application.VolunteerCommands;
using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class ChildCommandHandlerTests
{
    [Fact]
    public async Task CreateGuest_AddsGuestToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new CreateGuestCommandHandler(repository);

        var result = await handler.ExecuteAsync(
            new CreateGuestCommand(EventId: 5, "Ada", null, GuestCount: 2, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Guests);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CreateMeal_AddsMealToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new CreateMealCommandHandler(repository);

        var result = await handler.ExecuteAsync(
            new CreateMealCommand(EventId: 5, "Soup", "Warm soup", Category: 1, QuantityNeeded: 20, QuantityPrepared: 5, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Meals);
    }

    [Fact]
    public async Task CreateVolunteer_AddsVolunteerToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new CreateVolunteerCommandHandler(repository);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(EventId: 5, MemberId: 42, Role: 1, HoursScheduled: 4.5m, Notes: null, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Volunteers);
    }

    [Fact]
    public async Task CreateDonation_AddsDonationToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new CreateDonationCommandHandler(repository);

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(EventId: 5, "Grace", "Bread", Quantity: 6, Notes: null, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Donations);
    }

    [Fact]
    public async Task CreateGuest_MissingEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(null);
        var handler = new CreateGuestCommandHandler(repository);

        var result = await handler.ExecuteAsync(
            new CreateGuestCommand(EventId: 999, "Ada", null, GuestCount: 2, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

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
        return result.Value;
    }

    private sealed class FakeEventRepository(Event? eventAggregate) : IRepository<Event, EventId>
    {
        public Event? Event { get; } = eventAggregate;
        public int UpdateCalls { get; private set; }
        public FakeUnitOfWork UnitOfWork { get; } = new();
        IUnitOfWork IRepository<Event, EventId>.UnitOfWork => UnitOfWork;

        public Task<Event?> GetByIdAsync(EventId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Event);

        public Task AddAsync(Event entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public void Update(Event entity) => UpdateCalls++;

        public void Delete(Event entity) { }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }
    }
}
