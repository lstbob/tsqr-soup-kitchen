namespace TSQR.SoupKitchen.Application.VolunteerCommands;

public record CreateVolunteerCommand(
    int EventId,
    int MemberId,
    int Role,
    decimal? HoursScheduled,
    string? Notes,
    int CommunityId);

public sealed class CreateVolunteerCommandHandler(
    IEventLookup events,
    IVolunteerShiftRepository shifts,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateVolunteerCommand, Result<VolunteerId>>
{
    private static ValidationError AlreadySignedUp() =>
        new("memberId", "Member is already signed up for this event.");

    public async Task<Result<VolunteerId>> ExecuteAsync(CreateVolunteerCommand request, CancellationToken ct = default)
    {
        var eventId = new EventId(request.EventId);
        if (!await events.ExistsInCommunityAsync(eventId, request.CommunityId, ct))
            return new NotFoundError("EventNotFound", "Event not found.");

        if (await shifts.HasActiveSignUpAsync(eventId, request.MemberId, request.CommunityId, ct))
            return AlreadySignedUp();

        var created = VolunteerShift.Create(
            request.EventId,
            request.MemberId,
            (VolunteerRole)request.Role,
            request.HoursScheduled,
            request.Notes,
            request.CommunityId);
        if (created.IsFailure)
            return created.Error;

        var shift = created.Value;
        if (!await shifts.TryAddAsync(shift, ct))
            return AlreadySignedUp();

        await shifts.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(shift, dispatcher, ct);
        return shift.Id;
    }
}
