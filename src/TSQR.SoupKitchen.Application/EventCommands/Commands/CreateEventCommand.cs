namespace TSQR.SoupKitchen.Application.EventCommands;

public record CreateEventCommand(
    string Name,
    string Description,
    DateTime EventDate,
    string Location,
    int? MaxGuests);

public sealed class CreateEventCommandHandler(
    IRepository<Event, EventId> eventRepository) : IInteractor<CreateEventCommand, Result<EventId>>
{
    public async Task<Result<EventId>> ExecuteAsync(CreateEventCommand request, CancellationToken ct = default)
    {
        var @event = new Event(request.Name, request.Description, request.EventDate, request.Location, request.MaxGuests);
        await eventRepository.AddAsync(@event, ct);
        await eventRepository.UnitOfWork.SaveChangesAsync(ct);
        return @event.Id;
    }
}
