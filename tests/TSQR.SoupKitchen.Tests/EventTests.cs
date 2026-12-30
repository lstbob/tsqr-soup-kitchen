using TSQR.Common.Errors;
using System.Reflection;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class EventTests
{
    [Fact]
    public void Create_SetsPlannedDefaults()
    {
        var eventDate = DateTime.UtcNow.Date.AddDays(30).AddHours(18);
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

        Assert.True(soupKitchenEvent.Activate().IsSuccess);
        Assert.Equal(EventStatus.Active, soupKitchenEvent.Status);

        Assert.True(soupKitchenEvent.Complete().IsSuccess);
        Assert.Equal(EventStatus.Completed, soupKitchenEvent.Status);

        var cancelCompleted = soupKitchenEvent.Cancel();
        Assert.True(cancelCompleted.IsFailure);
        Assert.Equal(EventStatus.Completed, soupKitchenEvent.Status);

        var cancelled = NewEvent();
        Assert.True(cancelled.Cancel().IsSuccess);
        Assert.Equal(EventStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public void LifecycleMethods_RejectIllegalTransitions()
    {
        var planned = NewEvent();
        var completePlanned = planned.Complete();
        Assert.True(completePlanned.IsFailure);
        Assert.IsType<ValidationError>(completePlanned.Error);
        Assert.Equal(EventStatus.Planned, planned.Status);

        var completed = NewEvent();
        Assert.True(completed.Activate().IsSuccess);
        Assert.True(completed.Complete().IsSuccess);

        var activateCompleted = completed.Activate();
        Assert.True(activateCompleted.IsFailure);
        Assert.IsType<ValidationError>(activateCompleted.Error);
        Assert.Equal(EventStatus.Completed, completed.Status);

        var cancelled = NewEvent();
        Assert.True(cancelled.Cancel().IsSuccess);

        var activateCancelled = cancelled.Activate();
        Assert.True(activateCancelled.IsFailure);
        Assert.Equal(EventStatus.Cancelled, cancelled.Status);

        var completeCancelled = cancelled.Complete();
        Assert.True(completeCancelled.IsFailure);
        Assert.Equal(EventStatus.Cancelled, cancelled.Status);

        var cancelCancelled = cancelled.Cancel();
        Assert.True(cancelCancelled.IsFailure);
        Assert.Equal(EventStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public void UpdateDetails_IllegalStatusTransition_ReturnsErrorAndLeavesFieldsUnchanged()
    {
        var soupKitchenEvent = NewEvent();
        Assert.True(soupKitchenEvent.Activate().IsSuccess);
        Assert.True(soupKitchenEvent.Complete().IsSuccess);

        var result = soupKitchenEvent.UpdateDetails(
            "New Name",
            "New Description",
            DateTime.UtcNow.AddDays(2),
            "New Location",
            EventStatus.Active,
            maxGuests: 120,
            communityId: 1);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Dinner", soupKitchenEvent.Name);
        Assert.Equal("Description", soupKitchenEvent.Description);
        Assert.Equal("Hall", soupKitchenEvent.Location);
        Assert.Equal(EventStatus.Completed, soupKitchenEvent.Status);
        Assert.Equal(50, soupKitchenEvent.MaxGuests);
    }

    [Fact]
    public void UpdateDetails_SameStatusOnCompletedEvent_UpdatesDetails()
    {
        var soupKitchenEvent = NewEvent();
        Assert.True(soupKitchenEvent.Activate().IsSuccess);
        Assert.True(soupKitchenEvent.Complete().IsSuccess);

        var result = soupKitchenEvent.UpdateDetails(
            "New Name",
            "New Description",
            DateTime.UtcNow.AddDays(2),
            "New Location",
            EventStatus.Completed,
            maxGuests: 120,
            communityId: 1);

        Assert.True(result.IsSuccess);
        Assert.Equal("New Name", soupKitchenEvent.Name);
        Assert.Equal("New Description", soupKitchenEvent.Description);
        Assert.Equal("New Location", soupKitchenEvent.Location);
        Assert.Equal(EventStatus.Completed, soupKitchenEvent.Status);
        Assert.Equal(120, soupKitchenEvent.MaxGuests);
    }

    [Fact]
    public void UpdateDetails_UndefinedStatus_ReturnsError()
    {
        var soupKitchenEvent = NewEvent();

        var result = soupKitchenEvent.UpdateDetails(
            "New Name",
            "New Description",
            DateTime.UtcNow.AddDays(2),
            "New Location",
            (EventStatus)99,
            maxGuests: 120,
            communityId: 1);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Dinner", soupKitchenEvent.Name);
        Assert.Equal(EventStatus.Planned, soupKitchenEvent.Status);
    }

    [Fact]
    public void UpdateDetails_ReplacesMutableFieldsAndPreservesCommunityAndCreatedAt()
    {
        var soupKitchenEvent = NewEvent();
        var createdAt = soupKitchenEvent.CreatedAt;
        var newDate = new DateTime(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);

        var result = soupKitchenEvent.UpdateDetails(
            "New Name",
            "New Description",
            newDate,
            "New Location",
            EventStatus.Active,
            maxGuests: 120,
            communityId: 1);

        Assert.True(result.IsSuccess);
        Assert.Equal("New Name", soupKitchenEvent.Name);
        Assert.Equal("New Description", soupKitchenEvent.Description);
        Assert.Equal(newDate, soupKitchenEvent.EventDate);
        Assert.Equal("New Location", soupKitchenEvent.Location);
        Assert.Equal(EventStatus.Active, soupKitchenEvent.Status);
        Assert.Equal(120, soupKitchenEvent.MaxGuests);
        Assert.Equal(1, soupKitchenEvent.CommunityId);
        Assert.Equal(createdAt, soupKitchenEvent.CreatedAt);
    }

    [Fact]
    public void UpdateDetails_CrossCommunity_ReturnsErrorAndLeavesEventUnchanged()
    {
        var soupKitchenEvent = NewEvent();

        var result = soupKitchenEvent.UpdateDetails(
            "Hijacked",
            "Hijacked",
            DateTime.UtcNow.AddDays(2),
            "Other Hall",
            EventStatus.Active,
            maxGuests: 120,
            communityId: 99);

        Assert.True(result.IsFailure);
        Assert.IsType<DomainError>(result.Error);
        Assert.Equal("Dinner", soupKitchenEvent.Name);
        Assert.Equal("Description", soupKitchenEvent.Description);
        Assert.Equal("Hall", soupKitchenEvent.Location);
        Assert.Equal(EventStatus.Planned, soupKitchenEvent.Status);
        Assert.Equal(50, soupKitchenEvent.MaxGuests);
        Assert.Equal(1, soupKitchenEvent.CommunityId);
    }

    [Fact]
    public void UpdateDetails_MaxGuestsBelowOccupancy_ReturnsErrorAndLeavesEventUnchanged()
    {
        var soupKitchenEvent = NewEvent(maxGuests: 10);
        soupKitchenEvent.SetAssignedId(new EventId(10));
        Assert.True(soupKitchenEvent.AddGuest("Ada", null, 5, communityId: 1).IsSuccess);

        var result = soupKitchenEvent.UpdateDetails(
            "Hijacked",
            "Hijacked",
            DateTime.UtcNow.AddDays(2),
            "Other Hall",
            EventStatus.Active,
            maxGuests: 4,
            communityId: 1);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("maxGuests", error.Code);
        Assert.Equal("Dinner", soupKitchenEvent.Name);
        Assert.Equal(EventStatus.Planned, soupKitchenEvent.Status);
        Assert.Equal(10, soupKitchenEvent.MaxGuests);
    }

    [Fact]
    public void UpdateDetails_ZeroMaxGuests_ReturnsError()
    {
        var soupKitchenEvent = NewEvent();

        var result = soupKitchenEvent.UpdateDetails(
            "New Name",
            "New Description",
            DateTime.UtcNow.AddDays(2),
            "New Location",
            EventStatus.Active,
            maxGuests: 0,
            communityId: 1);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("maxGuests", error.Code);
        Assert.Equal(50, soupKitchenEvent.MaxGuests);
    }

    [Fact]
    public void AddChildEntities_AddsToExistingEventAggregate()
    {
        var soupKitchenEvent = NewEvent();
        soupKitchenEvent.SetAssignedId(new EventId(10));

        var meal = soupKitchenEvent.AddMeal(
            "Soup", "Warm soup", MealCategory.Soup, 20, 5, 1);
        var guest = soupKitchenEvent.AddGuest("Ada", "ada@example.com", 2, 1);

        Assert.True(meal.IsSuccess);
        Assert.True(guest.IsSuccess);
        Assert.Single(soupKitchenEvent.Meals);
        Assert.Single(soupKitchenEvent.Guests);
        Assert.Equal(10, meal.Value.EventId);
        Assert.Equal(10, guest.Value.EventId);
        Assert.Collection(
            soupKitchenEvent.DomainEvents,
            domainEvent => Assert.IsType<MealAddedDomainEvent>(domainEvent),
            domainEvent => Assert.IsType<GuestRegisteredDomainEvent>(domainEvent));
    }

    [Fact]
    public void MarkCreated_RaisesEventCreatedWithAssignedId()
    {
        var soupKitchenEvent = NewEvent();
        soupKitchenEvent.SetAssignedId(new EventId(17));

        soupKitchenEvent.MarkCreated();

        var domainEvent = Assert.IsType<EventCreatedDomainEvent>(Assert.Single(soupKitchenEvent.DomainEvents));
        Assert.Equal(17, domainEvent.EventId.Value);
        Assert.Equal(soupKitchenEvent.Name, domainEvent.Name);
        Assert.Equal(soupKitchenEvent.CommunityId, domainEvent.CommunityId);
    }

    [Fact]
    public void AddGuest_CommunityMismatch_ReturnsValidationError()
    {
        var soupKitchenEvent = NewEvent();
        soupKitchenEvent.SetAssignedId(new EventId(10));

        var result = soupKitchenEvent.AddGuest("Ada", null, 1, communityId: 99);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("communityId", error.Code);
        Assert.Empty(soupKitchenEvent.Guests);
    }

    [Fact]
    public void AddGuest_TransientEvent_ReturnsValidationError()
    {
        var soupKitchenEvent = NewEvent();

        var result = soupKitchenEvent.AddGuest("Ada", null, 1, communityId: 1);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Id", error.Code);
        Assert.Empty(soupKitchenEvent.Guests);
    }

    [Fact]
    public void AddGuest_ExactlyAtCapacity_Succeeds()
    {
        var soupKitchenEvent = NewEvent(maxGuests: 5);
        soupKitchenEvent.SetAssignedId(new EventId(10));

        var result = soupKitchenEvent.AddGuest("Ada", null, 5, communityId: 1);

        Assert.True(result.IsSuccess);
        Assert.Single(soupKitchenEvent.Guests);
        Assert.True(soupKitchenEvent.HasCapacity(0));
    }

    [Fact]
    public void AddGuest_OverCapacity_ReturnsValidationErrorWithoutAddingGuest()
    {
        var soupKitchenEvent = NewEvent(maxGuests: 5);
        soupKitchenEvent.SetAssignedId(new EventId(10));
        Assert.True(soupKitchenEvent.AddGuest("Ada", null, 3, communityId: 1).IsSuccess);

        var result = soupKitchenEvent.AddGuest("Grace", null, 3, communityId: 1);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("guestCount", error.Code);
        Assert.Single(soupKitchenEvent.Guests);
        Assert.False(soupKitchenEvent.HasCapacity(3));
    }

    [Fact]
    public void AddGuest_CancelledGuestReleasesCapacity()
    {
        var soupKitchenEvent = NewEvent(maxGuests: 5);
        soupKitchenEvent.SetAssignedId(new EventId(10));
        var first = soupKitchenEvent.AddGuest("Ada", null, 3, communityId: 1);
        Assert.True(first.IsSuccess);
        Assert.True(first.Value.Cancel().IsSuccess);

        var result = soupKitchenEvent.AddGuest("Grace", null, 3, communityId: 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, soupKitchenEvent.Guests.Count);
        Assert.Equal(GuestStatus.Cancelled, first.Value.Status);
        Assert.Equal(GuestStatus.Pending, result.Value.Status);
    }

    [Fact]
    public void AddGuest_UnlimitedCapacity_Succeeds()
    {
        var soupKitchenEvent = NewEvent(maxGuests: null);
        soupKitchenEvent.SetAssignedId(new EventId(10));

        var result = soupKitchenEvent.AddGuest("Ada", null, 1000, communityId: 1);

        Assert.True(result.IsSuccess);
        Assert.Single(soupKitchenEvent.Guests);
    }

    [Fact]
    public void Event_HasNoReferenceToDonation()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var members = typeof(Event).GetMembers(all);
        var offending = new List<string>();

        foreach (var member in members)
        {
            if (member.Name.Contains("Donation", StringComparison.OrdinalIgnoreCase))
                offending.Add(member.Name);

            var types = new List<Type>();
            switch (member)
            {
                case FieldInfo field:
                    types.Add(field.FieldType);
                    break;
                case PropertyInfo property:
                    types.Add(property.PropertyType);
                    break;
                case MethodBase method:
                    types.AddRange(method.GetParameters().Select(p => p.ParameterType));
                    if (method is MethodInfo info)
                        types.Add(info.ReturnType);
                    break;
            }

            if (types.Any(RefersToDonation))
                offending.Add(member.Name);
        }

        Assert.Empty(offending);
    }

    private static bool RefersToDonation(Type type) =>
        type == typeof(Donation)
        || type == typeof(DonationId)
        || (type.HasElementType && RefersToDonation(type.GetElementType()!))
        || (type.IsGenericType && type.GetGenericArguments().Any(RefersToDonation));

    [Fact]
    public void Event_HasNoMemberReferringToVolunteerOrVolunteerShift()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var offending = new List<string>();

        foreach (var member in typeof(Event).GetMembers(all))
        {
            if (member.Name.Contains("Volunteer", StringComparison.OrdinalIgnoreCase))
                offending.Add(member.Name);

            var types = new List<Type>();
            switch (member)
            {
                case FieldInfo field:
                    types.Add(field.FieldType);
                    break;
                case PropertyInfo property:
                    types.Add(property.PropertyType);
                    break;
                case MethodBase method:
                    types.AddRange(method.GetParameters().Select(p => p.ParameterType));
                    if (method is MethodInfo info)
                        types.Add(info.ReturnType);
                    break;
            }

            if (types.Any(RefersToVolunteer))
                offending.Add(member.Name);
        }

        Assert.Empty(offending);
    }

    private static bool RefersToVolunteer(Type type) =>
        type.Name.Contains("Volunteer", StringComparison.Ordinal)
        || (type.HasElementType && RefersToVolunteer(type.GetElementType()!))
        || (type.IsGenericType && type.GetGenericArguments().Any(RefersToVolunteer));

    [Fact]
    public void RegisterGuest_WhenCapacityWouldBeExceeded_IsRejected()
    {
        var soupKitchenEvent = NewEvent(maxGuests: 4);
        soupKitchenEvent.SetAssignedId(new EventId(10));
        Assert.True(soupKitchenEvent.AddGuest("Ada", null, 3, communityId: 1).IsSuccess);

        var result = soupKitchenEvent.AddGuest("Grace", null, 2, communityId: 1);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("guestCount", error.Code);
        Assert.Single(soupKitchenEvent.Guests);
    }

    private static Event NewEvent(int? maxGuests = 50)
    {
        var result = Event.Create(
            "Dinner", "Description", DateTime.UtcNow.AddDays(1), "Hall", maxGuests, 1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
