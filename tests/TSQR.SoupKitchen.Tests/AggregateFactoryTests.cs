using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.GuestAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.MealAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.VolunteerAggregate;

namespace TSQR.SoupKitchen.Tests;

public class AggregateFactoryTests
{
    [Fact]
    public void EventCreate_ValidInput_ReturnsPlannedEvent()
    {
        var result = Event.Create(
            "Community Dinner",
            "Monthly meal",
            DateTime.UtcNow.AddDays(1),
            "Main Hall",
            maxGuests: 60,
            communityId: 4);

        Assert.True(result.IsSuccess);
        Assert.Equal(EventStatus.Planned, result.Value.Status);
    }

    [Fact]
    public void EventCreate_BlankName_ReturnsValidationError()
    {
        var result = Event.Create(
            " ",
            "Monthly meal",
            DateTime.UtcNow.AddDays(1),
            "Main Hall",
            maxGuests: 60,
            communityId: 4);

        AssertValidationError(result, "name");
    }

    [Fact]
    public void EventCreate_PastDate_ReturnsValidationError()
    {
        var result = Event.Create(
            "Community Dinner",
            "Monthly meal",
            DateTime.UtcNow.AddDays(-1),
            "Main Hall",
            maxGuests: 60,
            communityId: 4);

        AssertValidationError(result, "eventDate");
    }

    [Fact]
    public void EventCreate_ZeroMaxGuests_ReturnsValidationError()
    {
        var result = Event.Create(
            "Community Dinner",
            "Monthly meal",
            DateTime.UtcNow.AddDays(1),
            "Main Hall",
            maxGuests: 0,
            communityId: 4);

        AssertValidationError(result, "maxGuests");
    }

    [Fact]
    public void GuestCreate_ValidInput_ReturnsPendingGuest()
    {
        var result = Guest.Create(1, "Ada", "ada@example.com", 3, 4);

        Assert.True(result.IsSuccess);
        Assert.Equal(GuestStatus.Pending, result.Value.Status);
    }

    [Fact]
    public void GuestCreate_ZeroGuestCount_ReturnsValidationError()
    {
        var result = Guest.Create(1, "Ada", null, 0, 4);

        AssertValidationError(result, "guestCount");
    }

    [Fact]
    public void MealCreate_ValidInput_ReturnsMeal()
    {
        var result = Meal.Create(1, "Soup", "Warm soup", MealCategory.Soup, 10, 2, 4);

        Assert.True(result.IsSuccess);
        Assert.Equal(MealCategory.Soup, result.Value.Category);
    }

    [Fact]
    public void MealCreate_NegativePreparedQuantity_ReturnsValidationError()
    {
        var result = Meal.Create(1, "Soup", "Warm soup", MealCategory.Soup, 10, -1, 4);

        AssertValidationError(result, "quantityPrepared");
    }

    [Fact]
    public void MealCreate_UndefinedCategory_ReturnsValidationError()
    {
        var result = Meal.Create(1, "Soup", "Warm soup", (MealCategory)0, 10, 2, 4);

        AssertValidationError(result, "category");
    }

    [Fact]
    public void VolunteerCreate_ValidInput_ReturnsPendingVolunteer()
    {
        var result = Volunteer.Create(1, 42, VolunteerRole.Cook, 4.5m, "Arrive early", 4);

        Assert.True(result.IsSuccess);
        Assert.Equal(VolunteerStatus.Pending, result.Value.Status);
    }

    [Fact]
    public void VolunteerCreate_NegativeHours_ReturnsValidationError()
    {
        var result = Volunteer.Create(1, 42, VolunteerRole.Cook, -1m, null, 4);

        AssertValidationError(result, "hoursScheduled");
    }

    [Fact]
    public void VolunteerCreate_ZeroMemberId_ReturnsValidationError()
    {
        var result = Volunteer.Create(1, 0, VolunteerRole.Cook, 1m, null, 4);

        AssertValidationError(result, "memberId");
    }

    [Fact]
    public void DonationCreate_ValidInput_ReturnsDonation()
    {
        var result = Donation.Create(1, "Ada", "Bread", 5, "Fresh", 4);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.Quantity);
    }

    [Fact]
    public void DonationCreate_BlankDonor_ReturnsValidationError()
    {
        var result = Donation.Create(1, "", "Bread", 5, null, 4);

        AssertValidationError(result, "donorName");
    }

    [Fact]
    public void DonationCreate_ZeroQuantity_ReturnsValidationError()
    {
        var result = Donation.Create(1, "Ada", "Bread", 0, null, 4);

        AssertValidationError(result, "quantity");
    }

    private static void AssertValidationError<T>(Result<T> result, string code)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(code, error.Code);
    }
}
