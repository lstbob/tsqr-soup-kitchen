namespace TSQR.SoupKitchen.Domain.Aggregates.GuestAggregate;

public sealed class Guest : Entity<GuestId>, IAggregateRoot
{
    public int EventId { get; private set; }
    public string Name { get; private set; }
    public string? ContactInfo { get; private set; }
    public int GuestCount { get; private set; }
    public GuestStatus Status { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public int CommunityId { get; private set; }

    private Guest() : base(default!) { }

    public Guest(int eventId, string name, string? contactInfo, int guestCount, int communityId)
        : base(new GuestId(0))
    {
        EventId = eventId;
        Name = name;
        ContactInfo = contactInfo;
        GuestCount = guestCount;
        Status = GuestStatus.Pending;
        RegisteredAt = DateTime.UtcNow;
        CommunityId = communityId;
    }

    public void Confirm()
    {
        Status = GuestStatus.Confirmed;
    }

    public void Cancel()
    {
        Status = GuestStatus.Cancelled;
    }
}
