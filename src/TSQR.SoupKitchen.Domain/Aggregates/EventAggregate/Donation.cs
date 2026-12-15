namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class Donation : Entity<DonationId>
{
    public int EventId { get; private set; }
    public string DonorName { get; private set; }
    public string Item { get; private set; }
    public int Quantity { get; private set; }
    public DateTime DonationDate { get; private set; }
    public string? Notes { get; private set; }
    public int CommunityId { get; private set; }

    private Donation() : base(default!)
    {
        DonorName = string.Empty;
        Item = string.Empty;
    }

    internal Donation(int eventId, string donorName, string item, int quantity, string? notes, int communityId)
        : base(new DonationId(0))
    {
        EventId = eventId;
        DonorName = donorName;
        Item = item;
        Quantity = quantity;
        DonationDate = DateTime.UtcNow;
        Notes = notes;
        CommunityId = communityId;
    }

    public static Result<Donation> Create(
        int eventId,
        string donorName,
        string item,
        int quantity,
        string? notes,
        int communityId)
    {
        var eventResult = eventId.ValidatePositive(nameof(eventId));
        if (eventResult.IsFailure)
            return eventResult.Error;

        var donorResult = donorName.Validate(nameof(donorName));
        if (donorResult.IsFailure)
            return donorResult.Error;

        var itemResult = item.Validate(nameof(item));
        if (itemResult.IsFailure)
            return itemResult.Error;

        var quantityResult = quantity.ValidatePositive(nameof(quantity));
        if (quantityResult.IsFailure)
            return quantityResult.Error;

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        return new Donation(eventId, donorName, item, quantity, notes, communityId);
    }

    public Result CorrectQuantity(int quantity)
    {
        var quantityResult = quantity.ValidatePositive(nameof(quantity));
        if (quantityResult.IsFailure)
            return quantityResult.Error;

        Quantity = quantity;
        return Result.Success();
    }
}
