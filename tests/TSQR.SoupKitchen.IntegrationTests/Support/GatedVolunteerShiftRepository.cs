using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

internal sealed class GatedVolunteerShiftRepository(
    IVolunteerShiftRepository inner,
    DonationLoadGate gate) : IVolunteerShiftRepository
{
    public IUnitOfWork UnitOfWork => inner.UnitOfWork;

    public async Task<bool> HasActiveSignUpAsync(
        EventId eventId, int memberId, int communityId, CancellationToken cancellationToken = default)
    {
        var exists = await inner.HasActiveSignUpAsync(eventId, memberId, communityId, cancellationToken);
        await gate.ArriveAsync(cancellationToken);
        return exists;
    }

    public Task<bool> TryAddAsync(VolunteerShift shift, CancellationToken cancellationToken = default) =>
        inner.TryAddAsync(shift, cancellationToken);

    public Task<VolunteerShift?> GetByIdAsync(VolunteerId id, CancellationToken cancellationToken = default) =>
        inner.GetByIdAsync(id, cancellationToken);

    public Task AddAsync(VolunteerShift entity, CancellationToken cancellationToken = default) =>
        inner.AddAsync(entity, cancellationToken);

    public void Update(VolunteerShift entity) => inner.Update(entity);

    public void Delete(VolunteerShift entity) => inner.Delete(entity);
}
