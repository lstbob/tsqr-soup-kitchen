namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed record EventCreatedDomainEvent(
    EventId EventId,
    string Name,
    int CommunityId) : DomainEvent;

public sealed record MealAddedDomainEvent(
    EventId EventId,
    string Name,
    MealCategory Category,
    int QuantityNeeded,
    int CommunityId) : DomainEvent;

public sealed record GuestRegisteredDomainEvent(
    EventId EventId,
    string Name,
    int GuestCount,
    int CommunityId) : DomainEvent;

public sealed record VolunteerSignedUpDomainEvent(
    EventId EventId,
    int MemberId,
    VolunteerRole Role,
    int CommunityId) : DomainEvent;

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
