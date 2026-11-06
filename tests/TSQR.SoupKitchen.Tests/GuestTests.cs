using TSQR.SoupKitchen.Domain.Aggregates.GuestAggregate;

namespace TSQR.SoupKitchen.Tests;

public class GuestTests
{
    [Fact]
    public void Constructor_SetsPendingDefaults()
    {
        var before = DateTime.UtcNow;

        var guest = new Guest(
            eventId: 5,
            name: "Ada",
            contactInfo: "ada@example.com",
            guestCount: 3,
            communityId: 9);

        var after = DateTime.UtcNow;

        Assert.Equal(5, guest.EventId);
        Assert.Equal("Ada", guest.Name);
        Assert.Equal("ada@example.com", guest.ContactInfo);
        Assert.Equal(3, guest.GuestCount);
        Assert.Equal(9, guest.CommunityId);
        Assert.Equal(GuestStatus.Pending, guest.Status);
        Assert.InRange(guest.RegisteredAt, before, after);
        Assert.Equal(DateTimeKind.Utc, guest.RegisteredAt.Kind);
    }

    [Fact]
    public void ConfirmAndCancel_SetExpectedStatuses()
    {
        var guest = NewGuest();

        guest.Confirm();
        Assert.Equal(GuestStatus.Confirmed, guest.Status);

        guest.Cancel();
        Assert.Equal(GuestStatus.Cancelled, guest.Status);
    }

    private static Guest NewGuest() => new(1, "Guest", null, 1, 1);
}
