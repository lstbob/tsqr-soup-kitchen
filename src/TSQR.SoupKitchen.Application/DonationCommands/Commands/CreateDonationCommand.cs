namespace TSQR.SoupKitchen.Application.DonationCommands;

public record CreateDonationCommand(
    int EventId,
    string DonorName,
    string Item,
    int Quantity,
    string? Notes,
    int CommunityId);

public sealed class CreateDonationCommandHandler(
    IEventLookup events,
    IRepository<Donation, DonationId> donations,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateDonationCommand, Result<DonationId>>
{
    public async Task<Result<DonationId>> ExecuteAsync(CreateDonationCommand request, CancellationToken ct = default)
    {
        if (!await events.ExistsInCommunityAsync(new EventId(request.EventId), request.CommunityId, ct))
            return new NotFoundError("EventNotFound", "Event not found.");

        var created = Donation.Create(
            request.EventId,
            request.DonorName,
            request.Item,
            request.Quantity,
            request.Notes,
            request.CommunityId);
        if (created.IsFailure)
            return created.Error;

        var donation = created.Value;
        await donations.AddAsync(donation, ct);
        await donations.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(donation, dispatcher, ct);
        return donation.Id;
    }
}
