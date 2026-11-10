namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class Event : Entity<EventId>, IAggregateRoot
{
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime EventDate { get; private set; }
    public string Location { get; private set; }
    public EventStatus Status { get; private set; }
    public int? MaxGuests { get; private set; }
    public int CommunityId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Event() : base(default!) { }

    internal Event(
        string name,
        string description,
        DateTime eventDate,
        string location,
        int? maxGuests,
        int communityId) : base(new EventId(0))
    {
        Name = name;
        Description = description;
        EventDate = eventDate;
        Location = location;
        Status = EventStatus.Planned;
        MaxGuests = maxGuests;
        CommunityId = communityId;
        CreatedAt = DateTime.UtcNow;
    }

    public static Result<Event> Create(
        string name,
        string description,
        DateTime eventDate,
        string location,
        int? maxGuests,
        int communityId)
    {
        var nameResult = name.Validate(nameof(name));
        if (nameResult.IsFailure)
            return nameResult.Error;

        var descriptionResult = description.Validate(nameof(description));
        if (descriptionResult.IsFailure)
            return descriptionResult.Error;

        var eventDateResult = eventDate.Validate(nameof(eventDate));
        if (eventDateResult.IsFailure)
            return eventDateResult.Error;

        if (eventDate.Date < DateTime.UtcNow.Date)
            return new ValidationError(nameof(eventDate), "Event date cannot be in the past.");

        var locationResult = location.Validate(nameof(location));
        if (locationResult.IsFailure)
            return locationResult.Error;

        if (maxGuests is <= 0)
            return new ValidationError(nameof(maxGuests), "Max guests must be greater than zero.");

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        return new Event(name, description, eventDate, location, maxGuests, communityId);
    }

    public void UpdateDetails(string name, string description, DateTime eventDate, string location, EventStatus status, int? maxGuests, int communityId)
    {
        Name = name;
        Description = description;
        EventDate = eventDate;
        Location = location;
        Status = status;
        MaxGuests = maxGuests;
        CommunityId = communityId;
    }

    public void Cancel()
    {
        Status = EventStatus.Cancelled;
    }

    public void Complete()
    {
        Status = EventStatus.Completed;
    }

    public void Activate()
    {
        Status = EventStatus.Active;
    }
}
