using TSQR.Common.Errors;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class GuestTests
{
    [Fact]
    public void Constructor_SetsPendingDefaults()
    {
        var before = DateTime.UtcNow;

        var createResult = Guest.Create(
            eventId: 5,
            name: "Ada",
            contactInfo: "ada@example.com",
            guestCount: 3,
            communityId: 9);

        var after = DateTime.UtcNow;

        Assert.True(createResult.IsSuccess);
        var guest = createResult.Value;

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

        Assert.True(guest.Confirm().IsSuccess);
        Assert.Equal(GuestStatus.Confirmed, guest.Status);

        Assert.True(guest.Cancel().IsSuccess);
        Assert.Equal(GuestStatus.Cancelled, guest.Status);
    }

    [Fact]
    public void Confirm_AfterConfirmation_ReturnsValidationErrorAndKeepsStatus()
    {
        var guest = NewGuest();
        Assert.True(guest.Confirm().IsSuccess);

        var result = guest.Confirm();

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(GuestStatus.Confirmed, guest.Status);
    }

    [Fact]
    public void Confirm_CancelledGuest_ReturnsValidationErrorAndKeepsStatus()
    {
        var guest = NewGuest();
        Assert.True(guest.Cancel().IsSuccess);

        var result = guest.Confirm();

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(GuestStatus.Cancelled, guest.Status);
    }

    [Fact]
    public void Cancel_CancelledGuest_ReturnsValidationError()
    {
        var guest = NewGuest();
        Assert.True(guest.Cancel().IsSuccess);

        var result = guest.Cancel();

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(GuestStatus.Cancelled, guest.Status);
    }

    private static Guest NewGuest()
    {
        var result = Guest.Create(1, "Guest", null, 1, 1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
