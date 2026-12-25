using TSQR.SoupKitchen.Domain;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

internal sealed class GatedDonationRepository(
    IRepository<Donation, DonationId> inner,
    DonationLoadGate gate) : IRepository<Donation, DonationId>
{
    public IUnitOfWork UnitOfWork => inner.UnitOfWork;

    public async Task<Donation?> GetByIdAsync(DonationId id, CancellationToken cancellationToken = default)
    {
        var loaded = await inner.GetByIdAsync(id, cancellationToken);
        await gate.ArriveAsync(cancellationToken);
        return loaded;
    }

    public Task AddAsync(Donation entity, CancellationToken cancellationToken = default) =>
        inner.AddAsync(entity, cancellationToken);

    public void Update(Donation entity) => inner.Update(entity);

    public void Delete(Donation entity) => inner.Delete(entity);
}
