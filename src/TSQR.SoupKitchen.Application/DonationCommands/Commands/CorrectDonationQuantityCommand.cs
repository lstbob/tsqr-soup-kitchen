namespace TSQR.SoupKitchen.Application.DonationCommands;

public record CorrectDonationQuantityCommand(
    int EventId,
    int DonationId,
    int Quantity,
    int CommunityId);

public sealed class CorrectDonationQuantityCommandHandler(
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<CorrectDonationQuantityCommand, Result>
{
    public async Task<Result> ExecuteAsync(CorrectDonationQuantityCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var donation = @event.Donations.FirstOrDefault(d => d.Id.Value == request.DonationId);
        if (donation is null)
            return new NotFoundError("DonationNotFound", "Donation not found.");

        var correctResult = @event.CorrectDonationQuantity(donation.Id, request.Quantity);
        if (correctResult.IsFailure)
            return correctResult;

        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return Result.Success();
    }
}
