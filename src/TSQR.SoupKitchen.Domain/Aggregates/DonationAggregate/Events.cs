using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;

public sealed record DonationReceivedDomainEvent(
    EventId EventId,
    string DonorName,
    string Item,
    int Quantity,
    int CommunityId) : DomainEvent;

public sealed record DonationQuantityCorrectedDomainEvent(
    EventId EventId,
    DonationId DonationId,
    int PreviousQuantity,
    int NewQuantity,
    int CommunityId) : DomainEvent;
