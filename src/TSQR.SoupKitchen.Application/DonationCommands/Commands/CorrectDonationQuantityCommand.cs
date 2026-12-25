namespace TSQR.SoupKitchen.Application.DonationCommands;

public record CorrectDonationQuantityCommand(
    int EventId,
    int DonationId,
    int Quantity,
    int CommunityId);

public sealed class CorrectDonationQuantityCommandHandler(
    IEventLookup events,
    IRepository<Donation, DonationId> donations,
    IDomainEventDispatcher dispatcher) : IInteractor<CorrectDonationQuantityCommand, Result>
{
    public async Task<Result> ExecuteAsync(CorrectDonationQuantityCommand request, CancellationToken ct = default)
    {
        if (!await events.ExistsInCommunityAsync(new EventId(request.EventId), request.CommunityId, ct))
            return new NotFoundError("EventNotFound", "Event not found.");

        var donation = await donations.GetByIdAsync(new DonationId(request.DonationId), ct);
        if (donation is null
            || donation.CommunityId != request.CommunityId
            || donation.EventId != request.EventId)
            return new NotFoundError("DonationNotFound", "Donation not found.");

        var correctResult = donation.CorrectQuantity(request.Quantity);
        if (correctResult.IsFailure)
            return correctResult;

        donations.Update(donation);
        await donations.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(donation, dispatcher, ct);
        return Result.Success();
    }
}
