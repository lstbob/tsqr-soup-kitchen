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
    IEventLookup events,
    IVolunteerShiftRepository shifts,
    IDomainEventDispatcher dispatcher) : IInteractor<TransitionVolunteerCommand, Result>
{
    public async Task<Result> ExecuteAsync(TransitionVolunteerCommand request, CancellationToken ct = default)
    {
        if (!await events.ExistsInCommunityAsync(new EventId(request.EventId), request.CommunityId, ct))
            return new NotFoundError("EventNotFound", "Event not found.");

        var volunteer = await shifts.GetByIdAsync(new VolunteerId(request.VolunteerId), ct);
        if (volunteer is null
            || volunteer.CommunityId != request.CommunityId
            || volunteer.EventId != request.EventId)
            return new NotFoundError("VolunteerNotFound", "Volunteer not found.");

        var transitionResult = request.Transition switch
        {
            VolunteerTransition.Confirm => volunteer.Confirm(),
            VolunteerTransition.Cancel => volunteer.Cancel(),
            _ => new ValidationError(nameof(request.Transition), "Unknown volunteer transition.")
        };
        if (transitionResult.IsFailure)
            return transitionResult;

        shifts.Update(volunteer);
        await shifts.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(volunteer, dispatcher, ct);
        return Result.Success();
    }
}
