namespace TSQR.SoupKitchen.Domain;

public interface IVolunteerShiftRepository : IRepository<VolunteerShift, VolunteerId>
{
    Task<bool> HasActiveSignUpAsync(EventId eventId, int memberId, int communityId, CancellationToken cancellationToken = default);

    Task<bool> TryAddAsync(VolunteerShift shift, CancellationToken cancellationToken = default);
}
