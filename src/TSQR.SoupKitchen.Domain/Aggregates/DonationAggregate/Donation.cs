using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;

public sealed class Donation : Entity<DonationId>, IAggregateRoot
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

        var donation = new Donation(eventId, donorName, item, quantity, notes, communityId);
        donation.AddDomainEvent(new DonationReceivedDomainEvent(new EventId(eventId), donorName, item, quantity, communityId));
        return donation;
    }

    public Result CorrectQuantity(int quantity)
    {
        var quantityResult = quantity.ValidatePositive(nameof(quantity));
        if (quantityResult.IsFailure)
            return quantityResult.Error;

        var previousQuantity = Quantity;
        Quantity = quantity;
        AddDomainEvent(new DonationQuantityCorrectedDomainEvent(new EventId(EventId), Id, previousQuantity, quantity, CommunityId));
        return Result.Success();
    }
}
