namespace TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;

public sealed class VolunteerId(int value) : ValueObject, IIntegerId
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
