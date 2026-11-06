using TSQR.SoupKitchen.Domain.Aggregates.VolunteerAggregate;

namespace TSQR.SoupKitchen.Tests;

public class VolunteerTests
{
    [Fact]
    public void Constructor_SetsPendingDefaults()
    {
        var volunteer = new Volunteer(
            eventId: 3,
            memberId: 42,
            role: VolunteerRole.Cook,
            hoursScheduled: 4.5m,
            notes: "Arrive early",
            communityId: 7);

        Assert.Equal(3, volunteer.EventId);
        Assert.Equal(42, volunteer.MemberId);
        Assert.Equal(VolunteerRole.Cook, volunteer.Role);
        Assert.Equal(4.5m, volunteer.HoursScheduled);
        Assert.Equal("Arrive early", volunteer.Notes);
        Assert.Equal(7, volunteer.CommunityId);
        Assert.Equal(VolunteerStatus.Pending, volunteer.Status);
    }

    [Fact]
    public void ConfirmAndCancel_SetExpectedStatuses()
    {
        var volunteer = NewVolunteer();

        volunteer.Confirm();
        Assert.Equal(VolunteerStatus.Confirmed, volunteer.Status);

        volunteer.Cancel();
        Assert.Equal(VolunteerStatus.Cancelled, volunteer.Status);
    }

    private static Volunteer NewVolunteer() =>
        new(1, 2, VolunteerRole.Server, null, null, 1);
}
