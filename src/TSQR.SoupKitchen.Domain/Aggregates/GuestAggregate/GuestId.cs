namespace TSQR.SoupKitchen.Domain.Aggregates.GuestAggregate;

public sealed class GuestId(int value) : ValueObject
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
