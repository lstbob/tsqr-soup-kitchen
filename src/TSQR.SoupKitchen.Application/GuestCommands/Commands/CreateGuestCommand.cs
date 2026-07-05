namespace TSQR.SoupKitchen.Application.GuestCommands;

public record CreateGuestCommand(
    int EventId,
    string Name,
    string? ContactInfo,
    int GuestCount,
    int CommunityId);

public sealed class CreateGuestCommandHandler(
    IRepository<Guest, GuestId> guestRepository) : IInteractor<CreateGuestCommand, Result<GuestId>>
{
    public async Task<Result<GuestId>> ExecuteAsync(CreateGuestCommand request, CancellationToken ct = default)
    {
        var guest = new Guest(request.EventId, request.Name, request.ContactInfo, request.GuestCount, request.CommunityId);
        await guestRepository.AddAsync(guest, ct);
        await guestRepository.UnitOfWork.SaveChangesAsync(ct);
        return guest.Id;
    }
}
