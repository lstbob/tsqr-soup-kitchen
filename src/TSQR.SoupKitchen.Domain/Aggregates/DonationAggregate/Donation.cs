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

    private Donation() : base(default!) { }

    public Donation(int eventId, string donorName, string item, int quantity, string? notes, int communityId)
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
}
