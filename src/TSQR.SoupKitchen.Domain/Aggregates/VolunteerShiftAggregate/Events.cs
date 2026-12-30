using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;

public sealed record VolunteerSignedUpDomainEvent(
    EventId EventId,
    int MemberId,
    VolunteerRole Role,
    int CommunityId) : DomainEvent;
