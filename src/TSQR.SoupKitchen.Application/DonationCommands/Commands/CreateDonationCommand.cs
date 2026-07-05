namespace TSQR.SoupKitchen.Application.DonationCommands;

public record CreateDonationCommand(
    int EventId,
    string DonorName,
    string Item,
    int Quantity,
    string? Notes);

public sealed class CreateDonationCommandHandler(
    IRepository<Donation, DonationId> donationRepository) : IInteractor<CreateDonationCommand, Result<DonationId>>
{
    public async Task<Result<DonationId>> ExecuteAsync(CreateDonationCommand request, CancellationToken ct = default)
    {
        var donation = new Donation(
            request.EventId,
            request.DonorName,
            request.Item,
            request.Quantity,
            request.Notes);
        await donationRepository.AddAsync(donation, ct);
        await donationRepository.UnitOfWork.SaveChangesAsync(ct);
        return donation.Id;
    }
}
