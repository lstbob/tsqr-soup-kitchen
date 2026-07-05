namespace TSQR.SoupKitchen.Infrastructure.Dapper;

internal sealed class EventIdHandler : SqlMapper.TypeHandler<EventId>
{
    public override EventId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, EventId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class MealIdHandler : SqlMapper.TypeHandler<MealId>
{
    public override MealId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, MealId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class VolunteerIdHandler : SqlMapper.TypeHandler<VolunteerId>
{
    public override VolunteerId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, VolunteerId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class DonationIdHandler : SqlMapper.TypeHandler<DonationId>
{
    public override DonationId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, DonationId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class GuestIdHandler : SqlMapper.TypeHandler<GuestId>
{
    public override GuestId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, GuestId? value) =>
        parameter.Value = value?.Value;
}

public static class TypeHandlerRegistrations
{
    private static bool _registered;
    private static readonly object Lock = new();

    public static void EnsureRegistered()
    {
        if (_registered) return;
        lock (Lock)
        {
            if (_registered) return;
            SqlMapper.AddTypeHandler(new EventIdHandler());
            SqlMapper.AddTypeHandler(new MealIdHandler());
            SqlMapper.AddTypeHandler(new VolunteerIdHandler());
            SqlMapper.AddTypeHandler(new DonationIdHandler());
            SqlMapper.AddTypeHandler(new GuestIdHandler());
            _registered = true;
        }
    }
}
