using TSQR.Common.Errors;

namespace TSQR.SoupKitchen.Application.EventCommands;

public record UpdateEventCommand(
    int Id,
    string Name,
    string Description,
    DateTime EventDate,
    string Location,
    int Status,
    int? MaxGuests,
    int CommunityId);

public sealed class UpdateEventCommandHandler(
    IRepository<Event, EventId> eventRepository) : IInteractor<UpdateEventCommand, Result>
{
    public async Task<Result> ExecuteAsync(UpdateEventCommand request, CancellationToken ct = default)
    {
        var @event = await eventRepository.GetByIdAsync(new EventId(request.Id), ct);
        if (@event is null)
            return new NotFoundError("Event", "Event not found.");

        @event.UpdateDetails(
            request.Name,
            request.Description,
            request.EventDate,
            request.Location,
            (EventStatus)request.Status,
            request.MaxGuests,
            request.CommunityId);

        eventRepository.Update(@event);
        await eventRepository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
