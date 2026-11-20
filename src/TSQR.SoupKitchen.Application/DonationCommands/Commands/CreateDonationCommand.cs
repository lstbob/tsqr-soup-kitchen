namespace TSQR.SoupKitchen.Application.DonationCommands;

public record CreateDonationCommand(
    int EventId,
    string DonorName,
    string Item,
    int Quantity,
    string? Notes,
    int CommunityId);

public sealed class CreateDonationCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateDonationCommand, Result<DonationId>>
{
    public async Task<Result<DonationId>> ExecuteAsync(CreateDonationCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var addResult = @event.AddDonation(
            request.DonorName,
            request.Item,
            request.Quantity,
            request.Notes,
            request.CommunityId);
        if (addResult.IsFailure)
            return addResult.Error;

        var donation = addResult.Value;
        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return donation.Id;
    }
}
