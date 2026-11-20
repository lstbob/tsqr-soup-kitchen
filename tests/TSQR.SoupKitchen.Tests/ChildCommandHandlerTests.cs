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
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateGuestCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateGuestCommand(EventId: 5, "Ada", null, GuestCount: 2, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Guests);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
        Assert.IsType<GuestRegisteredDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
    }

    [Fact]
    public async Task CreateMeal_AddsMealToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateMealCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateMealCommand(EventId: 5, "Soup", "Warm soup", Category: 1, QuantityNeeded: 20, QuantityPrepared: 5, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Meals);
        Assert.IsType<MealAddedDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
    }

    [Fact]
    public async Task CreateVolunteer_AddsVolunteerToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(EventId: 5, MemberId: 42, Role: 1, HoursScheduled: 4.5m, Notes: null, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Volunteers);
        Assert.IsType<VolunteerSignedUpDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
    }

    [Fact]
    public async Task CreateVolunteer_DuplicateMember_ReturnsValidationErrorWithoutSaving()
    {
        var eventAggregate = NewEvent();
        eventAggregate.AddVolunteer(42, VolunteerRole.Cook, 4.5m, null, 4);
        var repository = new FakeEventRepository(eventAggregate);
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(EventId: 5, MemberId: 42, Role: 2, HoursScheduled: 2m, Notes: null, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("memberId", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Single(repository.Event!.Volunteers);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateDonation_AddsDonationToEventAggregate()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateDonationCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(EventId: 5, "Grace", "Bread", Quantity: 6, Notes: null, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Single(repository.Event!.Donations);
        Assert.IsType<DonationReceivedDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
    }

    [Fact]
    public async Task CreateGuest_MissingEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(null);
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateGuestCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateGuestCommand(EventId: 999, "Ada", null, GuestCount: 2, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateGuest_CrossCommunityEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateGuestCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateGuestCommand(EventId: 5, "Ada", null, GuestCount: 2, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Empty(repository.Event!.Guests);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateMeal_CrossCommunityEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateMealCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateMealCommand(
                EventId: 5,
                "Soup",
                "Warm soup",
                Category: 1,
                QuantityNeeded: 20,
                QuantityPrepared: 5,
                CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Empty(repository.Event!.Meals);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateVolunteer_CrossCommunityEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(
                EventId: 5,
                MemberId: 42,
                Role: 1,
                HoursScheduled: 4.5m,
                Notes: null,
                CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Empty(repository.Event!.Volunteers);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateDonation_CrossCommunityEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(NewEvent());
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateDonationCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(
                EventId: 5,
                "Grace",
                "Bread",
                Quantity: 6,
                Notes: null,
                CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Empty(repository.Event!.Donations);
        Assert.Empty(dispatcher.PostCommitDispatched);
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

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.CompletedTask;
        }
    }
}
