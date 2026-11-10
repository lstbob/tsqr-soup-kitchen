namespace TSQR.SoupKitchen.Application.DonationCommands;

public record CreateDonationCommand(
    int EventId,
    string DonorName,
    string Item,
    int Quantity,
    string? Notes,
    int CommunityId);

public sealed class CreateDonationCommandHandler(
    IRepository<Donation, DonationId> donationRepository) : IInteractor<CreateDonationCommand, Result<DonationId>>
{
    public async Task<Result<DonationId>> ExecuteAsync(CreateDonationCommand request, CancellationToken ct = default)
    {
        var createResult = Donation.Create(
            request.EventId,
            request.DonorName,
            request.Item,
            request.Quantity,
            request.Notes,
            request.CommunityId);
        if (createResult.IsFailure)
            return createResult.Error;

        var donation = createResult.Value;
        await donationRepository.AddAsync(donation, ct);
        await donationRepository.UnitOfWork.SaveChangesAsync(ct);
        return donation.Id;
    }
}
