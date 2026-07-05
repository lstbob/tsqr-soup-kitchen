namespace TSQR.SoupKitchen.Domain.Aggregates.VolunteerAggregate;

public sealed class Volunteer : Entity<VolunteerId>, IAggregateRoot
{
    public int EventId { get; private set; }
    public int MemberId { get; private set; }
    public VolunteerRole Role { get; private set; }
    public VolunteerStatus Status { get; private set; }
    public decimal? HoursScheduled { get; private set; }
    public string? Notes { get; private set; }
    public int CommunityId { get; private set; }

    private Volunteer() : base(default!) { }

    public Volunteer(int eventId, int memberId, VolunteerRole role, decimal? hoursScheduled, string? notes, int communityId)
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

    public void Confirm()
    {
        Status = VolunteerStatus.Confirmed;
    }

    public void Cancel()
    {
        Status = VolunteerStatus.Cancelled;
    }
}
