namespace TSQR.SoupKitchen.Application.VolunteerCommands;

public enum VolunteerTransition
{
    Confirm = 1,
    Cancel = 2
}

public record TransitionVolunteerCommand(
    int EventId,
    int VolunteerId,
    VolunteerTransition Transition,
    int CommunityId);

public sealed class TransitionVolunteerCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<TransitionVolunteerCommand, Result>
{
    public async Task<Result> ExecuteAsync(TransitionVolunteerCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var volunteer = @event.Volunteers.FirstOrDefault(v => v.Id.Value == request.VolunteerId);
        if (volunteer is null)
            return new NotFoundError("VolunteerNotFound", "Volunteer not found.");

        var transitionResult = request.Transition switch
        {
            VolunteerTransition.Confirm => volunteer.Confirm(),
            VolunteerTransition.Cancel => volunteer.Cancel(),
            _ => new ValidationError(nameof(request.Transition), "Unknown volunteer transition.")
        };
        if (transitionResult.IsFailure)
            return transitionResult;

        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return Result.Success();
    }
}
