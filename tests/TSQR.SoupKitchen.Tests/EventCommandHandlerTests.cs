using TSQR.Common.DomainKernel;
using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.SoupKitchen.Application.EventCommands;
using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class EventCommandHandlerTests
{
    [Fact]
    public async Task CreateEvent_PersistsEventAndReturnsId()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var handler = new CreateEventCommandHandler(repository, new RecordingDomainEventDispatcher());
        var eventDate = new DateTime(2027, 3, 1, 17, 30, 0, DateTimeKind.Utc);

        var result = await handler.ExecuteAsync(new CreateEventCommand(
            "Community Dinner",
            "Monthly meal",
            eventDate,
            "Main Hall",
            MaxGuests: 60,
            CommunityId: 4));

        Assert.True(result.IsSuccess);
        var created = Assert.Single(repository.Items);
        Assert.Equal("Community Dinner", created.Name);
        Assert.Equal(eventDate, created.EventDate);
        Assert.Equal(60, created.MaxGuests);
        Assert.Equal(4, created.CommunityId);
        Assert.Equal(EventStatus.Planned, created.Status);
        Assert.Equal(1, uow.SaveCount);
        Assert.Equal(created.Id, result.Value);
    }

    [Fact]
    public async Task CreateEvent_InvalidInput_ReturnsValidationErrorWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var handler = new CreateEventCommandHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new CreateEventCommand(
            " ",
            "Monthly meal",
            DateTime.UtcNow.AddDays(1),
            "Main Hall",
            MaxGuests: 60,
            CommunityId: 4));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(repository.Items);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateEvent_MissingEvent_ReturnsNotFoundWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var handler = new UpdateEventCommandHandler(repository);

        var result = await handler.ExecuteAsync(new UpdateEventCommand(
            Id: 999,
            Name: "Name",
            Description: "Description",
            EventDate: DateTime.UtcNow,
            Location: "Hall",
            Status: (int)EventStatus.Active,
            MaxGuests: 10,
            CommunityId: 1));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("Event", error.Code);
        Assert.Equal(0, uow.SaveCount);
        Assert.Empty(repository.Updated);
    }

    [Fact]
    public async Task UpdateEvent_ExistingEvent_UpdatesAndSaves()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var existingResult = Event.Create(
            "Old Name",
            "Old Description",
            DateTime.UtcNow.AddDays(1),
            "Old Hall",
            20,
            1);
        Assert.True(existingResult.IsSuccess);
        var existing = existingResult.Value;
        repository.Items.Add(existing);
        var handler = new UpdateEventCommandHandler(repository);
        var newDate = new DateTime(2027, 5, 20, 18, 0, 0, DateTimeKind.Utc);

        var result = await handler.ExecuteAsync(new UpdateEventCommand(
            Id: existing.Id.Value,
            Name: "New Name",
            Description: "New Description",
            EventDate: newDate,
            Location: "New Hall",
            Status: (int)EventStatus.Active,
            MaxGuests: 100,
            CommunityId: 1));

        Assert.True(result.IsSuccess);
        Assert.Equal("New Name", existing.Name);
        Assert.Equal("New Description", existing.Description);
        Assert.Equal(newDate, existing.EventDate);
        Assert.Equal("New Hall", existing.Location);
        Assert.Equal(EventStatus.Active, existing.Status);
        Assert.Equal(100, existing.MaxGuests);
        Assert.Equal(1, existing.CommunityId);
        Assert.Single(repository.Updated);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateEvent_IllegalTransition_ReturnsValidationErrorWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var existingResult = Event.Create(
            "Old Name",
            "Old Description",
            DateTime.UtcNow.AddDays(1),
            "Old Hall",
            20,
            1);
        Assert.True(existingResult.IsSuccess);
        var existing = existingResult.Value;
        Assert.True(existing.Activate().IsSuccess);
        Assert.True(existing.Complete().IsSuccess);
        repository.Items.Add(existing);
        var handler = new UpdateEventCommandHandler(repository);

        var result = await handler.ExecuteAsync(new UpdateEventCommand(
            Id: existing.Id.Value,
            Name: "New Name",
            Description: "New Description",
            EventDate: DateTime.UtcNow.AddDays(2),
            Location: "New Hall",
            Status: (int)EventStatus.Active,
            MaxGuests: 100,
            CommunityId: 1));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Old Name", existing.Name);
        Assert.Equal(EventStatus.Completed, existing.Status);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateEvent_UndefinedStatus_ReturnsValidationErrorWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var existingResult = Event.Create(
            "Old Name",
            "Old Description",
            DateTime.UtcNow.AddDays(1),
            "Old Hall",
            20,
            1);
        Assert.True(existingResult.IsSuccess);
        var existing = existingResult.Value;
        repository.Items.Add(existing);
        var handler = new UpdateEventCommandHandler(repository);

        var result = await handler.ExecuteAsync(new UpdateEventCommand(
            Id: existing.Id.Value,
            Name: "New Name",
            Description: "New Description",
            EventDate: DateTime.UtcNow.AddDays(2),
            Location: "New Hall",
            Status: 99,
            MaxGuests: 100,
            CommunityId: 1));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(EventStatus.Planned, existing.Status);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateEvent_CrossCommunity_ReturnsNotFoundWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Event, EventId>(uow);
        var existingResult = Event.Create(
            "Old Name",
            "Old Description",
            DateTime.UtcNow.AddDays(1),
            "Old Hall",
            20,
            1);
        Assert.True(existingResult.IsSuccess);
        var existing = existingResult.Value;
        repository.Items.Add(existing);
        var handler = new UpdateEventCommandHandler(repository);

        var result = await handler.ExecuteAsync(new UpdateEventCommand(
            Id: existing.Id.Value,
            Name: "Hijacked",
            Description: "Hijacked",
            EventDate: DateTime.UtcNow.AddDays(2),
            Location: "Other Hall",
            Status: (int)EventStatus.Active,
            MaxGuests: 100,
            CommunityId: 2));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("Event", error.Code);
        Assert.Equal("Old Name", existing.Name);
        Assert.Equal(1, existing.CommunityId);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, uow.SaveCount);
    }

    private sealed class FakeRepository<TAggregateRoot, TId>(FakeUnitOfWork uow)
        : IRepository<TAggregateRoot, TId>
        where TAggregateRoot : Entity<TId>, IAggregateRoot
        where TId : notnull, ValueObject
    {
        public List<TAggregateRoot> Items { get; } = [];
        public List<TAggregateRoot> Updated { get; } = [];
        public IUnitOfWork UnitOfWork { get; } = uow;

        public Task<TAggregateRoot?> GetByIdAsync(
            TId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(item => item.Id.Equals(id)));

        public Task AddAsync(
            TAggregateRoot entity, CancellationToken cancellationToken = default)
        {
            Items.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(TAggregateRoot entity) => Updated.Add(entity);

        public void Delete(TAggregateRoot entity) => Items.Remove(entity);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
