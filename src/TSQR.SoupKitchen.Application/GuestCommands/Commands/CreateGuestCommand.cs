namespace TSQR.SoupKitchen.Application.GuestCommands;

public record CreateGuestCommand(
    int EventId,
    string Name,
    string? ContactInfo,
    int GuestCount,
    int CommunityId);

public sealed class CreateGuestCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateGuestCommand, Result<GuestId>>
{
    public async Task<Result<GuestId>> ExecuteAsync(CreateGuestCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var addResult = @event.AddGuest(
            request.Name,
            request.ContactInfo,
            request.GuestCount,
            request.CommunityId);
        if (addResult.IsFailure)
            return addResult.Error;

        var guest = addResult.Value;
        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return guest.Id;
    }
}
