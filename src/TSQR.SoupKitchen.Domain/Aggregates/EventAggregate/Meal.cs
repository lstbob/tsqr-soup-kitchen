namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class Meal : Entity<MealId>
{
    public int EventId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public MealCategory Category { get; private set; }
    public int QuantityNeeded { get; private set; }
    public int QuantityPrepared { get; private set; }
    public int CommunityId { get; private set; }

    private Meal() : base(default!)
    {
        Name = string.Empty;
        Description = string.Empty;
    }

    internal Meal(int eventId, string name, string description, MealCategory category, int quantityNeeded, int quantityPrepared, int communityId)
        : base(new MealId(0))
    {
        EventId = eventId;
        Name = name;
        Description = description;
        Category = category;
        QuantityNeeded = quantityNeeded;
        QuantityPrepared = quantityPrepared;
        CommunityId = communityId;
    }

    public static Result<Meal> Create(
        int eventId,
        string name,
        string description,
        MealCategory category,
        int quantityNeeded,
        int quantityPrepared,
        int communityId)
    {
        var eventResult = eventId.ValidatePositive(nameof(eventId));
        if (eventResult.IsFailure)
            return eventResult.Error;

        var nameResult = name.Validate(nameof(name));
        if (nameResult.IsFailure)
            return nameResult.Error;

        var descriptionResult = description.Validate(nameof(description));
        if (descriptionResult.IsFailure)
            return descriptionResult.Error;

        var categoryResult = category.ValidateDefined(nameof(category));
        if (categoryResult.IsFailure)
            return categoryResult.Error;

        var neededResult = quantityNeeded.ValidatePositive(nameof(quantityNeeded));
        if (neededResult.IsFailure)
            return neededResult.Error;

        if (quantityPrepared < 0)
            return new ValidationError(nameof(quantityPrepared), "Quantity prepared cannot be negative.");

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        return new Meal(eventId, name, description, category, quantityNeeded, quantityPrepared, communityId);
    }

    public void UpdatePreparation(int quantityPrepared)
    {
        QuantityPrepared = quantityPrepared;
    }
}
