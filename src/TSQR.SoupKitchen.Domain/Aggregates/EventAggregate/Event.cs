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

    private readonly List<Meal> _meals = [];
    private readonly List<Guest> _guests = [];
    private readonly List<Volunteer> _volunteers = [];
    private readonly List<Donation> _donations = [];

    public IReadOnlyList<Meal> Meals => _meals;
    public IReadOnlyList<Guest> Guests => _guests;
    public IReadOnlyList<Volunteer> Volunteers => _volunteers;
    public IReadOnlyList<Donation> Donations => _donations;

    private Event() : base(default!)
    {
        Name = string.Empty;
        Description = string.Empty;
        Location = string.Empty;
    }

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

    public Result UpdateDetails(
        string name,
        string description,
        DateTime eventDate,
        string location,
        EventStatus status,
        int? maxGuests,
        int communityId)
    {
        if (communityId != CommunityId)
        {
            return new DomainError(
                nameof(communityId),
                "Event cannot be moved to another community.");
        }

        var statusResult = ValidateTransition(status);
        if (statusResult.IsFailure)
            return statusResult;

        if (maxGuests is <= 0)
            return new ValidationError(nameof(maxGuests), "Max guests must be greater than zero.");

        if (maxGuests is int max && max < OccupiedGuestCount())
            return new ValidationError(
                nameof(maxGuests),
                "Max guests cannot be lower than the current guest count.");

        Name = name;
        Description = description;
        EventDate = eventDate;
        Location = location;
        Status = status;
        MaxGuests = maxGuests;
        return Result.Success();
    }

    public Result Activate() => TransitionTo(EventStatus.Active);

    public Result Complete() => TransitionTo(EventStatus.Completed);

    public Result Cancel() => TransitionTo(EventStatus.Cancelled);

    private Result TransitionTo(EventStatus target)
    {
        if (target == Status)
            return new ValidationError(
                nameof(EventStatus),
                $"Event is already {Status}.");

        var validation = ValidateTransition(target);
        if (validation.IsFailure)
            return validation;

        Status = target;
        return Result.Success();
    }

    private Result ValidateTransition(EventStatus target)
    {
        if (!Enum.IsDefined(target))
            return new ValidationError(nameof(EventStatus), "Unknown event status.");

        if (target == Status)
            return Result.Success();

        return (Status, target) switch
        {
            (EventStatus.Planned, EventStatus.Active) => Result.Success(),
            (EventStatus.Active, EventStatus.Completed) => Result.Success(),
            (EventStatus.Planned or EventStatus.Active, EventStatus.Cancelled) => Result.Success(),
            _ => new ValidationError(
                nameof(EventStatus),
                $"Cannot transition event from {Status} to {target}."),
        };
    }

    public Result<Meal> AddMeal(
        string name,
        string description,
        MealCategory category,
        int quantityNeeded,
        int quantityPrepared,
        int communityId)
    {
        if (Id.Value <= 0)
            return new ValidationError(nameof(Id), "Event must be persisted before adding meals.");

        if (communityId != CommunityId)
            return new ValidationError(nameof(communityId), "Meal community must match the event community.");

        var result = Meal.Create(Id.Value, name, description, category, quantityNeeded, quantityPrepared, communityId);
        if (result.IsFailure)
            return result.Error;

        _meals.Add(result.Value);
        AddDomainEvent(new MealAddedDomainEvent(Id, result.Value.Name, result.Value.Category, result.Value.QuantityNeeded, communityId));
        return result.Value;
    }

    public Result<Guest> AddGuest(string name, string? contactInfo, int guestCount, int communityId)
    {
        if (Id.Value <= 0)
            return new ValidationError(nameof(Id), "Event must be persisted before adding guests.");

        if (communityId != CommunityId)
            return new ValidationError(nameof(communityId), "Guest community must match the event community.");

        var result = Guest.Create(Id.Value, name, contactInfo, guestCount, communityId);
        if (result.IsFailure)
            return result.Error;

        if (!HasCapacity(result.Value.GuestCount))
            return new ValidationError(
                nameof(guestCount),
                $"Event capacity of {MaxGuests} guests would be exceeded.");

        _guests.Add(result.Value);
        AddDomainEvent(new GuestRegisteredDomainEvent(Id, result.Value.Name, result.Value.GuestCount, communityId));
        return result.Value;
    }

    public bool HasCapacity(int guestCount)
    {
        if (MaxGuests is null)
            return true;

        return OccupiedGuestCount() + guestCount <= MaxGuests.Value;
    }

    private int OccupiedGuestCount() =>
        _guests
            .Where(g => g.Status != GuestStatus.Cancelled)
            .Sum(g => g.GuestCount);

    public Result<Volunteer> AddVolunteer(
        int memberId,
        VolunteerRole role,
        decimal? hoursScheduled,
        string? notes,
        int communityId)
    {
        if (Id.Value <= 0)
            return new ValidationError(nameof(Id), "Event must be persisted before adding volunteers.");

        if (communityId != CommunityId)
            return new ValidationError(nameof(communityId), "Volunteer community must match the event community.");

        if (_volunteers.Any(v => v.MemberId == memberId && v.Status != VolunteerStatus.Cancelled))
            return new ValidationError(nameof(memberId), "Member is already signed up for this event.");

        var result = Volunteer.Create(Id.Value, memberId, role, hoursScheduled, notes, communityId);
        if (result.IsFailure)
            return result.Error;

        _volunteers.Add(result.Value);
        AddDomainEvent(new VolunteerSignedUpDomainEvent(Id, memberId, role, communityId));
        return result.Value;
    }

    public Result<Donation> AddDonation(
        string donorName,
        string item,
        int quantity,
        string? notes,
        int communityId)
    {
        if (Id.Value <= 0)
            return new ValidationError(nameof(Id), "Event must be persisted before adding donations.");

        if (communityId != CommunityId)
            return new ValidationError(nameof(communityId), "Donation community must match the event community.");

        var result = Donation.Create(Id.Value, donorName, item, quantity, notes, communityId);
        if (result.IsFailure)
            return result.Error;

        _donations.Add(result.Value);
        AddDomainEvent(new DonationReceivedDomainEvent(Id, result.Value.DonorName, result.Value.Item, result.Value.Quantity, communityId));
        return result.Value;
    }

    public Result CorrectDonationQuantity(DonationId donationId, int quantity)
    {
        var donation = _donations.FirstOrDefault(d => d.Id.Equals(donationId));
        if (donation is null)
            return new ValidationError(nameof(donationId), "Donation not found for this event.");

        var previousQuantity = donation.Quantity;
        var result = donation.CorrectQuantity(quantity);
        if (result.IsFailure)
            return result;

        AddDomainEvent(new DonationQuantityCorrectedDomainEvent(
            Id,
            donation.Id,
            previousQuantity,
            donation.Quantity,
            CommunityId));
        return Result.Success();
    }

    internal void MarkCreated()
    {
        AddDomainEvent(new EventCreatedDomainEvent(Id, Name, CommunityId));
    }

    internal void LoadMeals(IEnumerable<Meal> meals)
    {
        _meals.Clear();
        _meals.AddRange(meals);
    }

    internal void LoadGuests(IEnumerable<Guest> guests)
    {
        _guests.Clear();
        _guests.AddRange(guests);
    }

    internal void LoadVolunteers(IEnumerable<Volunteer> volunteers)
    {
        _volunteers.Clear();
        _volunteers.AddRange(volunteers);
    }

    internal void LoadDonations(IEnumerable<Donation> donations)
    {
        _donations.Clear();
        _donations.AddRange(donations);
    }
}
