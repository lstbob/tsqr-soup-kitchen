namespace TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

public sealed class DonationId(int value) : ValueObject
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
