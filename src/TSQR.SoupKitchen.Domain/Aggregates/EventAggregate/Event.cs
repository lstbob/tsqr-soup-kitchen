namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class Event : Entity<EventId>, IAggregateRoot
{
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime EventDate { get; private set; }
    public string Location { get; private set; }
    public EventStatus Status { get; private set; }
    public int? MaxGuests { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Event() : base(default!) { }

    public Event(
        string name,
        string description,
        DateTime eventDate,
        string location,
        int? maxGuests) : base(new EventId(0))
    {
        Name = name;
        Description = description;
        EventDate = eventDate;
        Location = location;
        Status = EventStatus.Planned;
        MaxGuests = maxGuests;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(string name, string description, DateTime eventDate, string location, EventStatus status, int? maxGuests)
    {
        Name = name;
        Description = description;
        EventDate = eventDate;
        Location = location;
        Status = status;
        MaxGuests = maxGuests;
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
