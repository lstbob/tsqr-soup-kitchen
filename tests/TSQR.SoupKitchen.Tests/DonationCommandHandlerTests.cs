using TSQR.Common.Results;
using TSQR.Common.Errors;
using TSQR.SoupKitchen.Application.DonationCommands;
using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class DonationCommandHandlerTests
{
    [Fact]
    public async Task CreateDonation_AddsDonationAggregateAndDispatchesDonationReceived()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateDonationCommandHandler(events, donations, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(EventId: 5, "Grace", "Bread", Quantity: 6, Notes: null, CommunityId: 4));

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(donations.Added);
        Assert.Equal(result.Value, stored.Id);
        Assert.Equal(1, donations.UnitOfWork.SaveCalls);
        var received = Assert.IsType<DonationReceivedDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
        Assert.Equal(5, received.EventId.Value);
        Assert.Equal("Grace", received.DonorName);
        Assert.Equal("Bread", received.Item);
        Assert.Equal(6, received.Quantity);
        Assert.Equal(4, received.CommunityId);
        Assert.Empty(dispatcher.Dispatched);
    }

    [Fact]
    public async Task CreateDonation_KeepsRowVersionOfTheEvent()
    {
        var eventAggregate = NewEvent(communityId: 4);
        eventAggregate.SetRowVersion(42);
        var events = new FakeEventLookup().With(eventAggregate.Id.Value, eventAggregate.CommunityId);
        var donations = new FakeDonationRepository();
        var handler = new CreateDonationCommandHandler(events, donations, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(5, "Grace", "Bread", 6, null, 4));

        Assert.True(result.IsSuccess);
        Assert.Single(donations.Added);
        Assert.Equal(42, eventAggregate.RowVersion);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(99, 4)]
    public async Task CreateDonation_EventNotInCommunity_ReturnsEventNotFoundWithoutSaving(
        int eventId, int communityId)
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateDonationCommandHandler(events, donations, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(eventId, "Grace", "Bread", 6, null, communityId));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Empty(donations.Added);
        Assert.Equal(0, donations.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CreateDonation_InvalidInput_ReturnsValidationErrorWithoutSaving()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CreateDonationCommandHandler(events, donations, dispatcher);

        var result = await handler.ExecuteAsync(
            new CreateDonationCommand(5, "", "Bread", 6, null, 4));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(donations.Added);
        Assert.Equal(0, donations.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CorrectDonationQuantity_UpdatesDonationAndDispatchesCorrectedEvent()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var donation = donations.Seed(31, eventId: 5, communityId: 4, quantity: 6);
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CorrectDonationQuantityCommandHandler(events, donations, dispatcher);

        var result = await handler.ExecuteAsync(
            new CorrectDonationQuantityCommand(EventId: 5, DonationId: 31, Quantity: 9, CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(9, donation.Quantity);
        Assert.Equal(1, donations.UpdateCalls);
        Assert.Equal(1, donations.UnitOfWork.SaveCalls);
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
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var donation = donations.Seed(31, 5, 4, 6);
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new CorrectDonationQuantityCommandHandler(events, donations, dispatcher);

        var result = await handler.ExecuteAsync(
            new CorrectDonationQuantityCommand(5, 31, Quantity: 0, CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("quantity", error.Code);
        Assert.Equal(6, donation.Quantity);
        Assert.Equal(0, donations.UpdateCalls);
        Assert.Equal(0, donations.UnitOfWork.SaveCalls);
        Assert.Empty(dispatcher.PostCommitDispatched);
    }

    [Fact]
    public async Task CorrectDonationQuantity_MissingDonation_ReturnsDonationNotFound()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        donations.Seed(31, 5, 4, 6);
        var handler = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new CorrectDonationQuantityCommand(5, 99, 9, 4));

        AssertDonationNotFound(result, donations);
    }

    [Fact]
    public async Task CorrectDonationQuantity_DonationOfOtherCommunity_ReturnsDonationNotFound()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var donation = donations.Seed(31, 5, communityId: 7, quantity: 6);
        var handler = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new CorrectDonationQuantityCommand(5, 31, 9, 4));

        AssertDonationNotFound(result, donations);
        Assert.Equal(6, donation.Quantity);
    }

    [Fact]
    public async Task CorrectDonationQuantity_DonationOfOtherEvent_ReturnsDonationNotFound()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var donation = donations.Seed(31, eventId: 6, communityId: 4, quantity: 6);
        var handler = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new CorrectDonationQuantityCommand(5, 31, 9, 4));

        AssertDonationNotFound(result, donations);
        Assert.Equal(6, donation.Quantity);
    }

    [Fact]
    public async Task CorrectDonationQuantity_EventNotInCommunity_ReturnsEventNotFound()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var donation = donations.Seed(31, 5, 4, 6);
        var handler = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new CorrectDonationQuantityCommand(5, 31, 9, CommunityId: 5));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("EventNotFound", error.Code);
        Assert.Equal(6, donation.Quantity);
        Assert.Equal(0, donations.UpdateCalls);
        Assert.Equal(0, donations.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CorrectDonationQuantity_KeepsRowVersionOfTheEvent()
    {
        var eventAggregate = NewEvent(communityId: 4);
        eventAggregate.SetRowVersion(42);
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository();
        var donation = donations.Seed(31, 5, 4, 6);
        var handler = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new CorrectDonationQuantityCommand(5, 31, 9, 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(9, donation.Quantity);
        Assert.Equal(42, eventAggregate.RowVersion);
    }

    [Fact]
    public async Task CorrectDonationQuantity_ParallelCorrections_GiveOneSuccessAndOneConflict()
    {
        var events = new FakeEventLookup().With(5, 4);
        var donations = new FakeDonationRepository { LoadBarrierParties = 2 };
        donations.Seed(31, 5, 4, 6);
        var first = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());
        var second = new CorrectDonationQuantityCommandHandler(
            events, donations, new RecordingDomainEventDispatcher());

        var outcomes = await Task.WhenAll(
            Attempt(first, 9),
            Attempt(second, 12));

        var succeeded = Assert.Single(outcomes, o => o.Exception is null);
        var failed = Assert.Single(outcomes, o => o.Exception is not null);
        var conflict = Assert.IsType<ConcurrencyConflictException>(failed.Exception);
        Assert.Equal("Donations", conflict.EntityName);
        Assert.True(succeeded.Result!.Value.IsSuccess);
        Assert.Equal(succeeded.Quantity, donations.StoredQuantity(31));
    }

    [Fact]
    public void DonationHandlers_DoNotDependOnEventRepository()
    {
        foreach (var handler in new[] { typeof(CreateDonationCommandHandler), typeof(CorrectDonationQuantityCommandHandler) })
        {
            var parameters = handler.GetConstructors().Single().GetParameters().Select(p => p.ParameterType);
            Assert.DoesNotContain(typeof(IRepository<Event, EventId>), parameters);
            Assert.Contains(typeof(IRepository<Donation, DonationId>), parameters);
            Assert.Contains(typeof(IEventLookup), parameters);
        }
    }

    private static async Task<Attempted> Attempt(CorrectDonationQuantityCommandHandler handler, int quantity)
    {
        try
        {
            var result = await handler.ExecuteAsync(
                new CorrectDonationQuantityCommand(5, 31, quantity, 4));
            return new Attempted(quantity, result, null);
        }
        catch (Exception exception)
        {
            return new Attempted(quantity, null, exception);
        }
    }

    private static void AssertDonationNotFound(Result result, FakeDonationRepository donations)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("DonationNotFound", error.Code);
        Assert.Equal(0, donations.UpdateCalls);
        Assert.Equal(0, donations.UnitOfWork.SaveCalls);
    }

    private static Event NewEvent(int communityId)
    {
        var result = Event.Create(
            "Dinner", "Description", DateTime.UtcNow.AddDays(1), "Hall", 50, communityId);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new EventId(5));
        return result.Value;
    }

    private sealed record Attempted(int Quantity, Result? Result, Exception? Exception);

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

    private sealed class FakeDonationRepository : IRepository<Donation, DonationId>
    {
        private readonly object gate = new();
        private readonly Dictionary<int, (int EventId, int CommunityId, int Quantity, long Version)> rows = [];
        private readonly Dictionary<int, Donation> seeded = [];
        private TaskCompletionSource? barrier;
        private int arrived;

        public List<Donation> Added { get; } = [];
        public int UpdateCalls { get; private set; }
        public int LoadBarrierParties { get; set; }
        public FakeUnitOfWork UnitOfWork { get; } = new();
        IUnitOfWork IRepository<Donation, DonationId>.UnitOfWork => UnitOfWork;

        public Donation Seed(int id, int eventId, int communityId, int quantity)
        {
            var donation = Build(id, eventId, communityId, quantity, 1);
            rows[id] = (eventId, communityId, quantity, 1);
            seeded[id] = donation;
            return donation;
        }

        public int StoredQuantity(int id) => rows[id].Quantity;

        public async Task<Donation?> GetByIdAsync(DonationId id, CancellationToken cancellationToken = default)
        {
            if (!rows.TryGetValue(id.Value, out var row))
                return null;

            if (LoadBarrierParties == 0)
                return seeded[id.Value];

            Task wait;
            lock (gate)
            {
                barrier ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                if (++arrived >= LoadBarrierParties)
                    barrier.TrySetResult();
                wait = barrier.Task;
            }

            await wait.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            return Build(id.Value, row.EventId, row.CommunityId, row.Quantity, row.Version);
        }

        public Task AddAsync(Donation entity, CancellationToken cancellationToken = default)
        {
            entity.SetAssignedId(new DonationId(100 + Added.Count));
            Added.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(Donation entity)
        {
            lock (gate)
            {
                var row = rows[entity.Id.Value];
                if (row.Version != entity.RowVersion)
                    throw new ConcurrencyConflictException("Donations");

                rows[entity.Id.Value] = (row.EventId, row.CommunityId, entity.Quantity, row.Version + 1);
                entity.SetRowVersion(row.Version + 1);
                UpdateCalls++;
            }
        }

        public void Delete(Donation entity) { }

        private static Donation Build(int id, int eventId, int communityId, int quantity, long version)
        {
            var result = Donation.Create(eventId, "Grace", "Bread", quantity, null, communityId);
            Assert.True(result.IsSuccess);
            result.Value.SetAssignedId(new DonationId(id));
            result.Value.SetRowVersion(version);
            result.Value.ClearDomainEvents();
            return result.Value;
        }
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
