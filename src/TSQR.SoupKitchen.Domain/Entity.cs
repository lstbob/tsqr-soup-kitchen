namespace TSQR.SoupKitchen.Domain;

public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>
    /// Optimistic concurrency token for the persisted row. Relational
    /// repositories load it when an entity is rehydrated and require it to
    /// match before updating or soft-deleting the row.
    /// </summary>
    public long RowVersion { get; private set; }

    internal void SetRowVersion(long rowVersion) => RowVersion = rowVersion;

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public void AddDomainEvent(IDomainEvent eventItem)
    {
        ArgumentNullException.ThrowIfNull(eventItem);
        _domainEvents.Add(eventItem);
    }

    public void RemoveDomainEvent(IDomainEvent eventItem)
    {
        _domainEvents.Remove(eventItem);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}

public abstract class Entity<TId>(TId id) : Entity
    where TId : notnull, ValueObject
{
    private TId _id = id;

    public TId Id => _id;

    internal void SetAssignedId(TId id)
    {
        _id = id;
    }

    public bool IsTransient()
    {
        return Id.Equals(default(TId));
    }

    public override bool Equals(object? obj)
    {
        if (obj == null || !(obj is Entity<TId>))
            return false;
        if (ReferenceEquals(this, obj))
            return true;
        if (GetType() != obj.GetType())
            return false;
        Entity<TId> item = (Entity<TId>)obj;
        if (item.IsTransient() || IsTransient())
            return false;
        return item.Id == Id;
    }

    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }

    public static bool operator ==(Entity<TId> left, Entity<TId> right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(Entity<TId> left, Entity<TId> right)
    {
        return !Equals(left, right);
    }
}
