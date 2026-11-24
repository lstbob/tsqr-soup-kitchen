namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class Volunteer : Entity<VolunteerId>
{
    public int EventId { get; private set; }
    public int MemberId { get; private set; }
    public VolunteerRole Role { get; private set; }
    public VolunteerStatus Status { get; private set; }
    public decimal? HoursScheduled { get; private set; }
    public string? Notes { get; private set; }
    public int CommunityId { get; private set; }

    private Volunteer() : base(default!) { }

    internal Volunteer(int eventId, int memberId, VolunteerRole role, decimal? hoursScheduled, string? notes, int communityId)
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

    public static Result<Volunteer> Create(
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

        return new Volunteer(eventId, memberId, role, hoursScheduled, notes, communityId);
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
