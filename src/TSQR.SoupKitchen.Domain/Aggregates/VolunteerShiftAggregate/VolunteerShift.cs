using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;

public sealed class VolunteerShift : Entity<VolunteerId>, IAggregateRoot
{
    public int EventId { get; private set; }
    public int MemberId { get; private set; }
    public VolunteerRole Role { get; private set; }
    public VolunteerStatus Status { get; private set; }
    public decimal? HoursScheduled { get; private set; }
    public string? Notes { get; private set; }
    public int CommunityId { get; private set; }

    private VolunteerShift() : base(default!) { }

    internal VolunteerShift(int eventId, int memberId, VolunteerRole role, decimal? hoursScheduled, string? notes, int communityId)
        : base(new VolunteerId(0))
    {
        EventId = eventId;
        MemberId = memberId;
        Role = role;
        Status = VolunteerStatus.Pending;
        HoursScheduled = hoursScheduled;
        Notes = notes;
        CommunityId = communityId;
    }

    public static Result<VolunteerShift> Create(
        int eventId,
        int memberId,
        VolunteerRole role,
        decimal? hoursScheduled,
        string? notes,
        int communityId)
    {
        var eventResult = eventId.ValidatePositive(nameof(eventId));
        if (eventResult.IsFailure)
            return eventResult.Error;

        var memberResult = memberId.ValidatePositive(nameof(memberId));
        if (memberResult.IsFailure)
            return memberResult.Error;

        var roleResult = role.ValidateDefined(nameof(role));
        if (roleResult.IsFailure)
            return roleResult.Error;

        if (hoursScheduled is < 0)
            return new ValidationError(nameof(hoursScheduled), "Scheduled hours cannot be negative.");

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        var shift = new VolunteerShift(eventId, memberId, role, hoursScheduled, notes, communityId);
        shift.AddDomainEvent(new VolunteerSignedUpDomainEvent(new EventId(eventId), memberId, role, communityId));
        return shift;
    }

    public Result Confirm()
    {
        if (Status != VolunteerStatus.Pending)
            return new ValidationError(
                nameof(VolunteerStatus),
                $"Cannot confirm a volunteer with status {Status}.");

        Status = VolunteerStatus.Confirmed;
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status == VolunteerStatus.Cancelled)
            return new ValidationError(
                nameof(VolunteerStatus),
                "Volunteer is already cancelled.");

        Status = VolunteerStatus.Cancelled;
        return Result.Success();
    }
}
