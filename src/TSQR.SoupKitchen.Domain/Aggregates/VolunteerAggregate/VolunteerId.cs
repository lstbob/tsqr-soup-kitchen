namespace TSQR.SoupKitchen.Domain.Aggregates.VolunteerAggregate;

public sealed class VolunteerId(int value) : ValueObject
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
