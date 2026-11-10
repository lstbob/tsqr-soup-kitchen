using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class EventTests
{
    [Fact]
    public void Create_SetsPlannedDefaults()
    {
        var eventDate = new DateTime(2026, 12, 24, 18, 0, 0, DateTimeKind.Utc);
        var before = DateTime.UtcNow;

        var createResult = Event.Create(
            "Christmas Dinner",
            "A community meal",
            eventDate,
            "Main Hall",
            maxGuests: 80,
            communityId: 12);

        var after = DateTime.UtcNow;

        Assert.True(createResult.IsSuccess);
        var soupKitchenEvent = createResult.Value;

        Assert.Equal("Christmas Dinner", soupKitchenEvent.Name);
        Assert.Equal("A community meal", soupKitchenEvent.Description);
        Assert.Equal(eventDate, soupKitchenEvent.EventDate);
        Assert.Equal("Main Hall", soupKitchenEvent.Location);
        Assert.Equal(80, soupKitchenEvent.MaxGuests);
        Assert.Equal(12, soupKitchenEvent.CommunityId);
        Assert.Equal(EventStatus.Planned, soupKitchenEvent.Status);
        Assert.InRange(soupKitchenEvent.CreatedAt, before, after);
        Assert.Equal(DateTimeKind.Utc, soupKitchenEvent.CreatedAt.Kind);
    }

    [Fact]
    public void LifecycleMethods_SetExpectedStatuses()
    {
        var soupKitchenEvent = NewEvent();

        soupKitchenEvent.Activate();
        Assert.Equal(EventStatus.Active, soupKitchenEvent.Status);

        soupKitchenEvent.Complete();
        Assert.Equal(EventStatus.Completed, soupKitchenEvent.Status);

        soupKitchenEvent.Cancel();
        Assert.Equal(EventStatus.Cancelled, soupKitchenEvent.Status);
    }

    [Fact]
    public void UpdateDetails_ReplacesMutableFieldsAndPreservesCreatedAt()
    {
        var soupKitchenEvent = NewEvent();
        var createdAt = soupKitchenEvent.CreatedAt;
        var newDate = new DateTime(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);

        soupKitchenEvent.UpdateDetails(
            "New Name",
            "New Description",
            newDate,
            "New Location",
            EventStatus.Active,
            maxGuests: 120,
            communityId: 99);

        Assert.Equal("New Name", soupKitchenEvent.Name);
        Assert.Equal("New Description", soupKitchenEvent.Description);
        Assert.Equal(newDate, soupKitchenEvent.EventDate);
        Assert.Equal("New Location", soupKitchenEvent.Location);
        Assert.Equal(EventStatus.Active, soupKitchenEvent.Status);
        Assert.Equal(120, soupKitchenEvent.MaxGuests);
        Assert.Equal(99, soupKitchenEvent.CommunityId);
        Assert.Equal(createdAt, soupKitchenEvent.CreatedAt);
    }

    private static Event NewEvent()
    {
        var result = Event.Create(
            "Dinner", "Description", DateTime.UtcNow.AddDays(1), "Hall", 50, 1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
