namespace TSQR.SoupKitchen.Application.GuestCommands;

public enum GuestTransition
{
    Confirm = 1,
    Cancel = 2
}

public record TransitionGuestCommand(
    int EventId,
    int GuestId,
    GuestTransition Transition,
    int CommunityId);

public sealed class TransitionGuestCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<TransitionGuestCommand, Result>
{
    public async Task<Result> ExecuteAsync(TransitionGuestCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var guest = @event.Guests.FirstOrDefault(g => g.Id.Value == request.GuestId);
        if (guest is null)
            return new NotFoundError("GuestNotFound", "Guest not found.");

        var transitionResult = request.Transition switch
        {
            GuestTransition.Confirm => guest.Confirm(),
            GuestTransition.Cancel => guest.Cancel(),
            _ => new ValidationError(nameof(request.Transition), "Unknown guest transition.")
        };
        if (transitionResult.IsFailure)
            return transitionResult;

        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return Result.Success();
    }
}
