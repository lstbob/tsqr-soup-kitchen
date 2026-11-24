using TSQR.Common.Errors;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class VolunteerTests
{
    [Fact]
    public void Constructor_SetsPendingDefaults()
    {
        var createResult = Volunteer.Create(
            eventId: 3,
            memberId: 42,
            role: VolunteerRole.Cook,
            hoursScheduled: 4.5m,
            notes: "Arrive early",
            communityId: 7);

        Assert.True(createResult.IsSuccess);
        var volunteer = createResult.Value;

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

        Assert.True(volunteer.Confirm().IsSuccess);
        Assert.Equal(VolunteerStatus.Confirmed, volunteer.Status);

        Assert.True(volunteer.Cancel().IsSuccess);
        Assert.Equal(VolunteerStatus.Cancelled, volunteer.Status);
    }

    [Fact]
    public void Confirm_AfterConfirmation_ReturnsValidationErrorAndKeepsStatus()
    {
        var volunteer = NewVolunteer();
        Assert.True(volunteer.Confirm().IsSuccess);

        var result = volunteer.Confirm();

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(VolunteerStatus.Confirmed, volunteer.Status);
    }

    [Fact]
    public void Confirm_CancelledVolunteer_ReturnsValidationErrorAndKeepsStatus()
    {
        var volunteer = NewVolunteer();
        Assert.True(volunteer.Cancel().IsSuccess);

        var result = volunteer.Confirm();

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(VolunteerStatus.Cancelled, volunteer.Status);
    }

    [Fact]
    public void Cancel_CancelledVolunteer_ReturnsValidationError()
    {
        var volunteer = NewVolunteer();
        Assert.True(volunteer.Cancel().IsSuccess);

        var result = volunteer.Cancel();

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(VolunteerStatus.Cancelled, volunteer.Status);
    }

    private static Volunteer NewVolunteer()
    {
        var result = Volunteer.Create(1, 2, VolunteerRole.Server, null, null, 1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
