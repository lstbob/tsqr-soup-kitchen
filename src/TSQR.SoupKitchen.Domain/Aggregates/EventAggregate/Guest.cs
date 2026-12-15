namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class Guest : Entity<GuestId>
{
    public int EventId { get; private set; }
    public string Name { get; private set; }
    public string? ContactInfo { get; private set; }
    public int GuestCount { get; private set; }
    public GuestStatus Status { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public int CommunityId { get; private set; }

    private Guest() : base(default!)
    {
        Name = string.Empty;
    }

    internal Guest(int eventId, string name, string? contactInfo, int guestCount, int communityId)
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

    public static Result<Guest> Create(
        int eventId,
        string name,
        string? contactInfo,
        int guestCount,
        int communityId)
    {
        var eventResult = eventId.ValidatePositive(nameof(eventId));
        if (eventResult.IsFailure)
            return eventResult.Error;

        var nameResult = name.Validate(nameof(name));
        if (nameResult.IsFailure)
            return nameResult.Error;

        var guestCountResult = guestCount.ValidatePositive(nameof(guestCount));
        if (guestCountResult.IsFailure)
            return guestCountResult.Error;

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        return new Guest(eventId, name, contactInfo, guestCount, communityId);
    }

    public Result Confirm()
    {
        if (Status != GuestStatus.Pending)
            return new ValidationError(
                nameof(GuestStatus),
                $"Cannot confirm a guest with status {Status}.");

        Status = GuestStatus.Confirmed;
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status == GuestStatus.Cancelled)
            return new ValidationError(
                nameof(GuestStatus),
                "Guest is already cancelled.");

        Status = GuestStatus.Cancelled;
        return Result.Success();
    }
}
