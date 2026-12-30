using TSQR.Common.DomainKernel;
using TSQR.Common.Errors;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;

namespace TSQR.SoupKitchen.Tests;

public class VolunteerTests
{
    [Fact]
    public void Constructor_SetsPendingDefaults()
    {
        var createResult = VolunteerShift.Create(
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
    public void Create_RaisesVolunteerSignedUpDomainEvent()
    {
        var result = VolunteerShift.Create(3, 42, VolunteerRole.Cook, 4.5m, null, 7);

        Assert.True(result.IsSuccess);
        var signedUp = Assert.IsType<VolunteerSignedUpDomainEvent>(Assert.Single(result.Value.DomainEvents));
        Assert.Equal(3, signedUp.EventId.Value);
        Assert.Equal(42, signedUp.MemberId);
        Assert.Equal(VolunteerRole.Cook, signedUp.Role);
        Assert.Equal(7, signedUp.CommunityId);
    }

    [Fact]
    public void VolunteerShift_IsAggregateRootWithEventId()
    {
        Assert.True(typeof(IAggregateRoot).IsAssignableFrom(typeof(VolunteerShift)));
        var eventId = typeof(VolunteerShift).GetProperty(nameof(VolunteerShift.EventId));
        Assert.NotNull(eventId);
        Assert.Equal(typeof(int), eventId.PropertyType);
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

    private static VolunteerShift NewVolunteer()
    {
        var result = VolunteerShift.Create(1, 2, VolunteerRole.Server, null, null, 1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
