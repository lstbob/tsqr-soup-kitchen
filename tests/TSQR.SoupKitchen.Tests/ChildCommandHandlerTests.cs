using TSQR.Common.Errors;
using TSQR.SoupKitchen.Application.DonationCommands;
using TSQR.SoupKitchen.Application.EventCommands;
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

    [Fact]
    public async Task TransitionEvent_Activate_UpdatesStatusAndSaves()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new TransitionEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionEventCommand(EventId: 5, EventTransition.Activate, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(EventStatus.Active, repository.Event!.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionEvent_Complete_UpdatesStatusAndSaves()
    {
        var eventAggregate = NewEvent();
        Assert.True(eventAggregate.Activate().IsSuccess);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionEventCommand(EventId: 5, EventTransition.Complete, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(EventStatus.Completed, repository.Event!.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionEvent_Cancel_UpdatesStatusAndSaves()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new TransitionEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionEventCommand(EventId: 5, EventTransition.Cancel, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(EventStatus.Cancelled, repository.Event!.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionEvent_IllegalTransition_ReturnsValidationErrorWithoutSaving()
    {
        var eventAggregate = NewEvent();
        Assert.True(eventAggregate.Activate().IsSuccess);
        Assert.True(eventAggregate.Complete().IsSuccess);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionEventCommand(EventId: 5, EventTransition.Activate, CommunityId: 4));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(EventStatus.Completed, repository.Event!.Status);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionEvent_MissingEvent_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(null);
        var handler = new TransitionEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionEventCommand(EventId: 999, EventTransition.Activate, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionEvent_CrossCommunity_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeEventRepository(NewEvent());
        var handler = new TransitionEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionEventCommand(EventId: 5, EventTransition.Activate, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(EventStatus.Planned, repository.Event!.Status);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionGuest_Confirm_UpdatesStatusAndSaves()
    {
        var eventAggregate = NewEvent();
        var guest = AddGuest(eventAggregate, 11);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionGuestCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionGuestCommand(EventId: 5, GuestId: 11, GuestTransition.Confirm, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(GuestStatus.Confirmed, guest.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionGuest_CancelConfirmedGuest_UpdatesStatusAndSaves()
    {
        var eventAggregate = NewEvent();
        var guest = AddGuest(eventAggregate, 11);
        Assert.True(guest.Confirm().IsSuccess);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionGuestCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionGuestCommand(EventId: 5, GuestId: 11, GuestTransition.Cancel, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(GuestStatus.Cancelled, guest.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionGuest_IllegalTransition_ReturnsValidationErrorWithoutSaving()
    {
        var eventAggregate = NewEvent();
        var guest = AddGuest(eventAggregate, 11);
        Assert.True(guest.Cancel().IsSuccess);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionGuestCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionGuestCommand(EventId: 5, GuestId: 11, GuestTransition.Confirm, CommunityId: 4));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(GuestStatus.Cancelled, guest.Status);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionGuest_MissingGuest_ReturnsNotFoundWithoutSaving()
    {
        var eventAggregate = NewEvent();
        AddGuest(eventAggregate, 11);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionGuestCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionGuestCommand(EventId: 5, GuestId: 99, GuestTransition.Confirm, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("GuestNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionGuest_CrossCommunity_ReturnsNotFoundWithoutSaving()
    {
        var eventAggregate = NewEvent();
        AddGuest(eventAggregate, 11);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionGuestCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionGuestCommand(EventId: 5, GuestId: 11, GuestTransition.Confirm, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_Confirm_UpdatesStatusAndSaves()
    {
        var eventAggregate = NewEvent();
        var volunteer = AddVolunteer(eventAggregate, 21);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionVolunteerCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(EventId: 5, VolunteerId: 21, VolunteerTransition.Confirm, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(VolunteerStatus.Confirmed, volunteer.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_CancelConfirmedVolunteer_UpdatesStatusAndSaves()
    {
        var eventAggregate = NewEvent();
        var volunteer = AddVolunteer(eventAggregate, 21);
        Assert.True(volunteer.Confirm().IsSuccess);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionVolunteerCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(EventId: 5, VolunteerId: 21, VolunteerTransition.Cancel, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(VolunteerStatus.Cancelled, volunteer.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_IllegalTransition_ReturnsValidationErrorWithoutSaving()
    {
        var eventAggregate = NewEvent();
        var volunteer = AddVolunteer(eventAggregate, 21);
        Assert.True(volunteer.Cancel().IsSuccess);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionVolunteerCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(EventId: 5, VolunteerId: 21, VolunteerTransition.Confirm, CommunityId: 4));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(VolunteerStatus.Cancelled, volunteer.Status);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_MissingVolunteer_ReturnsNotFoundWithoutSaving()
    {
        var eventAggregate = NewEvent();
        AddVolunteer(eventAggregate, 21);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionVolunteerCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(EventId: 5, VolunteerId: 99, VolunteerTransition.Confirm, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("VolunteerNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_CrossCommunity_ReturnsNotFoundWithoutSaving()
    {
        var eventAggregate = NewEvent();
        AddVolunteer(eventAggregate, 21);
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new TransitionVolunteerCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(EventId: 5, VolunteerId: 21, VolunteerTransition.Confirm, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CorrectDonationQuantity_UpdatesQuantityAndRaisesEvent()
    {
        var eventAggregate = NewEvent();
        var donation = AddDonation(eventAggregate, 31);
        eventAggregate.ClearDomainEvents();
        var repository = new FakeEventRepository(eventAggregate);
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CorrectDonationQuantityCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CorrectDonationQuantityCommand(EventId: 5, DonationId: 31, Quantity: 9, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(9, donation.Quantity);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCalls);
        var corrected = Assert.IsType<DonationQuantityCorrectedDomainEvent>(
            Assert.Single(dispatcher.PostCommitDispatched));
        Assert.Equal(5, corrected.EventId.Value);
        Assert.Equal(31, corrected.DonationId.Value);
        Assert.Equal(6, corrected.PreviousQuantity);
        Assert.Equal(9, corrected.NewQuantity);
        Assert.Equal(4, corrected.CommunityId);
    }

    [Fact]
    public async Task CorrectDonationQuantity_InvalidQuantity_ReturnsValidationErrorWithoutSaving()
    {
        var eventAggregate = NewEvent();
        var donation = AddDonation(eventAggregate, 31);
        eventAggregate.ClearDomainEvents();
        var repository = new FakeEventRepository(eventAggregate);
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CorrectDonationQuantityCommandHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(
            new CorrectDonationQuantityCommand(EventId: 5, DonationId: 31, Quantity: 0, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("quantity", error.Code);
        Assert.Equal(6, donation.Quantity);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CorrectDonationQuantity_MissingDonation_ReturnsNotFoundWithoutSaving()
    {
        var eventAggregate = NewEvent();
        AddDonation(eventAggregate, 31);
        eventAggregate.ClearDomainEvents();
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new CorrectDonationQuantityCommandHandler(
            repository,
            new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new CorrectDonationQuantityCommand(EventId: 5, DonationId: 99, Quantity: 9, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("DonationNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CorrectDonationQuantity_CrossCommunity_ReturnsNotFoundWithoutSaving()
    {
        var eventAggregate = NewEvent();
        AddDonation(eventAggregate, 31);
        eventAggregate.ClearDomainEvents();
        var repository = new FakeEventRepository(eventAggregate);
        var handler = new CorrectDonationQuantityCommandHandler(
            repository,
            new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new CorrectDonationQuantityCommand(EventId: 5, DonationId: 31, Quantity: 9, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCalls);
    }

    private static Guest AddGuest(Event eventAggregate, int guestId)
    {
        var result = eventAggregate.AddGuest("Ada", null, 2, 4);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new GuestId(guestId));
        return result.Value;
    }

    private static Volunteer AddVolunteer(Event eventAggregate, int volunteerId)
    {
        var result = eventAggregate.AddVolunteer(42, VolunteerRole.Cook, 4.5m, null, 4);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new VolunteerId(volunteerId));
        return result.Value;
    }

    private static Donation AddDonation(Event eventAggregate, int donationId)
    {
        var result = eventAggregate.AddDonation("Grace", "Bread", 6, null, 4);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new DonationId(donationId));
        return result.Value;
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
