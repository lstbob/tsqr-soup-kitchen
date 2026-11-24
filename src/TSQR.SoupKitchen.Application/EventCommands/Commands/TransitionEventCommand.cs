namespace TSQR.SoupKitchen.Application.EventCommands;

public enum EventTransition
{
    Activate = 1,
    Complete = 2,
    Cancel = 3
}

public record TransitionEventCommand(
    int EventId,
    EventTransition Transition,
    int CommunityId);

public sealed class TransitionEventCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<TransitionEventCommand, Result>
{
    public async Task<Result> ExecuteAsync(TransitionEventCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var transitionResult = request.Transition switch
        {
            EventTransition.Activate => @event.Activate(),
            EventTransition.Complete => @event.Complete(),
            EventTransition.Cancel => @event.Cancel(),
            _ => new ValidationError(nameof(request.Transition), "Unknown event transition.")
        };
        if (transitionResult.IsFailure)
            return transitionResult;

        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return Result.Success();
    }
}
