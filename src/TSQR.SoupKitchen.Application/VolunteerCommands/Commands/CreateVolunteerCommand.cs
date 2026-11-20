namespace TSQR.SoupKitchen.Application.VolunteerCommands;

public record CreateVolunteerCommand(
    int EventId,
    int MemberId,
    int Role,
    decimal? HoursScheduled,
    string? Notes,
    int CommunityId);

public sealed class CreateVolunteerCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateVolunteerCommand, Result<VolunteerId>>
{
    public async Task<Result<VolunteerId>> ExecuteAsync(CreateVolunteerCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var addResult = @event.AddVolunteer(
            request.MemberId,
            (VolunteerRole)request.Role,
            request.HoursScheduled,
            request.Notes,
            request.CommunityId);
        if (addResult.IsFailure)
            return addResult.Error;

        var volunteer = addResult.Value;
        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return volunteer.Id;
    }
}
