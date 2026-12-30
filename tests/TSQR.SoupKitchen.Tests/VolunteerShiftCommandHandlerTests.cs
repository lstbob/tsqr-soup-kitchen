using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.SoupKitchen.Application.VolunteerCommands;
using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;

namespace TSQR.SoupKitchen.Tests;

public class VolunteerShiftCommandHandlerTests
{
    private const string DuplicateMessage = "Member is already signed up for this event.";

    [Fact]
    public async Task CreateVolunteer_StoresShiftSavesAndDispatchesVolunteerSignedUp()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(events, shifts, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(EventId: 5, MemberId: 42, Role: 1, HoursScheduled: 4.5m, Notes: null, CommunityId: 4));

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(shifts.Added);
        Assert.Equal(result.Value, stored.Id);
        Assert.Equal(1, shifts.UnitOfWork.SaveCalls);
        var signedUp = Assert.IsType<VolunteerSignedUpDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
        Assert.Equal(5, signedUp.EventId.Value);
        Assert.Equal(42, signedUp.MemberId);
        Assert.Equal(VolunteerRole.Cook, signedUp.Role);
        Assert.Equal(4, signedUp.CommunityId);
        Assert.Empty(dispatcher.Dispatched);
    }

    [Fact]
    public async Task CreateVolunteer_ActiveSignUpExists_ReturnsValidationErrorWithoutSaving()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository { HasActiveSignUp = true };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(events, shifts, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(5, 42, 2, 2m, null, 4));

        AssertDuplicate(result);
        Assert.Empty(shifts.Added);
        Assert.Equal(0, shifts.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateVolunteer_IndexRejectsParallelInsert_ReturnsSameValidationErrorWithoutSavingOrDispatching()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository { TryAddResult = false };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(events, shifts, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(5, 42, 1, null, null, 4));

        AssertDuplicate(result);
        Assert.Equal(1, shifts.TryAddCalls);
        Assert.Equal(0, shifts.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(99, 4)]
    public async Task CreateVolunteer_EventOfOtherCommunity_ReturnsEventNotFoundWithoutAdding(
        int eventId, int communityId)
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateVolunteerCommandHandler(events, shifts, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateVolunteerCommand(eventId, 42, 1, null, null, communityId));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(0, shifts.TryAddCalls);
        Assert.Empty(shifts.Added);
        Assert.Equal(0, shifts.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task TransitionVolunteer_Confirm_UpdatesStatusAndSaves()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var shift = shifts.Seed(21, eventId: 5, communityId: 4);
        var handler = new TransitionVolunteerCommandHandler(events, shifts, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(5, 21, VolunteerTransition.Confirm, 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(VolunteerStatus.Confirmed, shift.Status);
        Assert.Equal(1, shifts.UpdateCalls);
        Assert.Equal(1, shifts.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_CancelConfirmed_UpdatesStatusAndSaves()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var shift = shifts.Seed(21, 5, 4);
        Assert.True(shift.Confirm().IsSuccess);
        var handler = new TransitionVolunteerCommandHandler(events, shifts, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(5, 21, VolunteerTransition.Cancel, 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(VolunteerStatus.Cancelled, shift.Status);
        Assert.Equal(1, shifts.UpdateCalls);
        Assert.Equal(1, shifts.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_ConfirmCancelled_ReturnsValidationErrorWithoutSaving()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var shift = shifts.Seed(21, 5, 4);
        Assert.True(shift.Cancel().IsSuccess);
        var handler = new TransitionVolunteerCommandHandler(events, shifts, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(5, 21, VolunteerTransition.Confirm, 4));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(VolunteerStatus.Cancelled, shift.Status);
        Assert.Equal(0, shifts.UpdateCalls);
        Assert.Equal(0, shifts.UnitOfWork.SaveCalls);
    }

    [Theory]
    [InlineData(99, 5, 4)]
    [InlineData(21, 5, 7)]
    [InlineData(21, 6, 4)]
    public async Task TransitionVolunteer_MissingOrOtherCommunityOrOtherEventShift_ReturnsVolunteerNotFound(
        int requestedId, int shiftEventId, int shiftCommunityId)
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var shift = shifts.Seed(21, shiftEventId, shiftCommunityId);
        var handler = new TransitionVolunteerCommandHandler(events, shifts, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(5, requestedId, VolunteerTransition.Confirm, 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("VolunteerNotFound", error.Code);
        Assert.Equal(VolunteerStatus.Pending, shift.Status);
        Assert.Equal(0, shifts.UpdateCalls);
        Assert.Equal(0, shifts.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task TransitionVolunteer_EventNotInCommunity_ReturnsEventNotFound()
    {
        var events = new FakeEventLookup().With(5, 4);
        var shifts = new FakeVolunteerShiftRepository();
        var shift = shifts.Seed(21, 5, 4);
        var handler = new TransitionVolunteerCommandHandler(events, shifts, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new TransitionVolunteerCommand(5, 21, VolunteerTransition.Confirm, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(VolunteerStatus.Pending, shift.Status);
        Assert.Equal(0, shifts.UpdateCalls);
        Assert.Equal(0, shifts.UnitOfWork.SaveCalls);
    }

    [Fact]
    public void VolunteerHandlers_DoNotDependOnEventRepository()
    {
        foreach (var handler in new[] { typeof(CreateVolunteerCommandHandler), typeof(TransitionVolunteerCommandHandler) })
        {
            var parameters = handler.GetConstructors().Single().GetParameters().Select(p => p.ParameterType);
            Assert.DoesNotContain(typeof(IRepository<Event, EventId>), parameters);
            Assert.Contains(typeof(IVolunteerShiftRepository), parameters);
            Assert.Contains(typeof(IEventLookup), parameters);
        }
    }

    private static void AssertDuplicate(Result<VolunteerId> result)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("memberId", error.Code);
        Assert.Equal(DuplicateMessage, error.Message);
    }

    private sealed class FakeEventLookup : IEventLookup
    {
        private readonly Dictionary<int, int> communities = [];

        public FakeEventLookup With(int eventId, int communityId)
        {
            communities[eventId] = communityId;
            return this;
        }

        public Task<bool> ExistsInCommunityAsync(
            EventId id, int communityId, CancellationToken cancellationToken = default) =>
            Task.FromResult(communities.TryGetValue(id.Value, out var owner) && owner == communityId);
    }

    private sealed class FakeVolunteerShiftRepository : IVolunteerShiftRepository
    {
        private readonly Dictionary<int, VolunteerShift> seeded = [];

        public List<VolunteerShift> Added { get; } = [];
        public bool HasActiveSignUp { get; set; }
        public bool TryAddResult { get; set; } = true;
        public int TryAddCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public FakeUnitOfWork UnitOfWork { get; } = new();
        IUnitOfWork IRepository<VolunteerShift, VolunteerId>.UnitOfWork => UnitOfWork;

        public VolunteerShift Seed(int id, int eventId, int communityId)
        {
            var result = VolunteerShift.Create(eventId, 42, VolunteerRole.Cook, null, null, communityId);
            Assert.True(result.IsSuccess);
            result.Value.SetAssignedId(new VolunteerId(id));
            result.Value.SetRowVersion(1);
            result.Value.ClearDomainEvents();
            seeded[id] = result.Value;
            return result.Value;
        }

        public Task<bool> HasActiveSignUpAsync(
            EventId eventId, int memberId, int communityId, CancellationToken cancellationToken = default) =>
            Task.FromResult(HasActiveSignUp);

        public Task<bool> TryAddAsync(VolunteerShift shift, CancellationToken cancellationToken = default)
        {
            TryAddCalls++;
            if (!TryAddResult)
                return Task.FromResult(false);

            shift.SetAssignedId(new VolunteerId(100 + Added.Count));
            Added.Add(shift);
            return Task.FromResult(true);
        }

        public Task<VolunteerShift?> GetByIdAsync(VolunteerId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(seeded.GetValueOrDefault(id.Value));

        public Task AddAsync(VolunteerShift entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public void Update(VolunteerShift entity) => UpdateCalls++;

        public void Delete(VolunteerShift entity) { }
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
