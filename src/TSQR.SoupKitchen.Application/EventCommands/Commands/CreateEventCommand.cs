namespace TSQR.SoupKitchen.Application.EventCommands;

public record CreateEventCommand(
    string Name,
    string Description,
    DateTime EventDate,
    string Location,
    int? MaxGuests,
    int CommunityId);

public sealed class CreateEventCommandHandler(
    IRepository<Event, EventId> eventRepository,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateEventCommand, Result<EventId>>
{
    public async Task<Result<EventId>> ExecuteAsync(CreateEventCommand request, CancellationToken ct = default)
    {
        var createResult = Event.Create(
            request.Name,
            request.Description,
            request.EventDate,
            request.Location,
            request.MaxGuests,
            request.CommunityId);
        if (createResult.IsFailure)
            return createResult.Error;

        var @event = createResult.Value;
        await eventRepository.AddAsync(@event, ct);
        await eventRepository.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return @event.Id;
    }
}
