namespace TSQR.SoupKitchen.Domain.Aggregates.MealAggregate;

public sealed class Meal : Entity<MealId>, IAggregateRoot
{
    public int EventId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public MealCategory Category { get; private set; }
    public int QuantityNeeded { get; private set; }
    public int QuantityPrepared { get; private set; }
    public int CommunityId { get; private set; }

    private Meal() : base(default!) { }

    public Meal(int eventId, string name, string description, MealCategory category, int quantityNeeded, int quantityPrepared, int communityId)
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

    public void UpdatePreparation(int quantityPrepared)
    {
        QuantityPrepared = quantityPrepared;
    }
}
