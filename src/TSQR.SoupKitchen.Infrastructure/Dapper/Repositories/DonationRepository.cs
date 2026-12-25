namespace TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

public sealed class DonationRepository(ISqlUnitOfWork uow, ISqlEntityMapping<Donation> mapping)
    : SqlRepository<Donation, DonationId>(uow, mapping);
