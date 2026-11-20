namespace TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

public sealed class EventRepository(
    ISqlUnitOfWork uow,
    ISqlEntityMapping<Event> eventMapping,
    ISqlEntityMapping<Meal> mealMapping,
    ISqlEntityMapping<Guest> guestMapping,
    ISqlEntityMapping<Volunteer> volunteerMapping,
    ISqlEntityMapping<Donation> donationMapping)
    : IRepository<Event, EventId>
{
    public IUnitOfWork UnitOfWork => uow;

    public async Task<Event?> GetByIdAsync(EventId id, CancellationToken cancellationToken = default)
    {
        var @event = await eventMapping.GetByIdAsync(uow.Connection, id.Value);
        if (@event is null)
            return null;

        var communityId = @event.CommunityId;

        var meals = new List<Meal>();
        var mealIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Meals WHERE EventId = @EventId AND CommunityId = @CommunityId AND DeletedAt IS NULL",
            new { EventId = id.Value, CommunityId = communityId });
        foreach (var mealId in mealIds)
        {
            var meal = await mealMapping.GetByIdAsync(uow.Connection, mealId);
            if (meal is not null)
                meals.Add(meal);
        }

        var guests = new List<Guest>();
        var guestIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Guests WHERE EventId = @EventId AND CommunityId = @CommunityId AND DeletedAt IS NULL",
            new { EventId = id.Value, CommunityId = communityId });
        foreach (var guestId in guestIds)
        {
            var guest = await guestMapping.GetByIdAsync(uow.Connection, guestId);
            if (guest is not null)
                guests.Add(guest);
        }

        var volunteers = new List<Volunteer>();
        var volunteerIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Volunteers WHERE EventId = @EventId AND CommunityId = @CommunityId AND DeletedAt IS NULL",
            new { EventId = id.Value, CommunityId = communityId });
        foreach (var volunteerId in volunteerIds)
        {
            var volunteer = await volunteerMapping.GetByIdAsync(uow.Connection, volunteerId);
            if (volunteer is not null)
                volunteers.Add(volunteer);
        }

        var donations = new List<Donation>();
        var donationIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Donations WHERE EventId = @EventId AND CommunityId = @CommunityId AND DeletedAt IS NULL",
            new { EventId = id.Value, CommunityId = communityId });
        foreach (var donationId in donationIds)
        {
            var donation = await donationMapping.GetByIdAsync(uow.Connection, donationId);
            if (donation is not null)
                donations.Add(donation);
        }

        @event.LoadMeals(meals);
        @event.LoadGuests(guests);
        @event.LoadVolunteers(volunteers);
        @event.LoadDonations(donations);

        return @event;
    }

    public async Task AddAsync(Event entity, CancellationToken cancellationToken = default)
    {
        var id = await uow.Connection.ExecuteScalarAsync<int>(
            eventMapping.InsertSql,
            eventMapping.ToInsertParameters(entity));
        entity.SetAssignedId(new EventId(id));
        entity.SetRowVersion(eventMapping.GetRowVersion(uow.Connection, id));
        entity.MarkCreated();

        PersistChildren(entity);
    }

    public void Update(Event entity)
    {
        var newRowVersion = uow.Connection.ExecuteScalar<long>(
            eventMapping.UpdateSql,
            eventMapping.ToUpdateParameters(entity));

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException(eventMapping.TableName);

        entity.SetRowVersion(newRowVersion);
        PersistChildren(entity);
    }

    public void Delete(Event entity)
    {
        const string deletedBy = "system";

        var affected = uow.Connection.Execute(
            eventMapping.DeleteSql,
            eventMapping.ToDeleteParameters(entity, deletedBy));

        if (affected == 0)
            throw new ConcurrencyConflictException(eventMapping.TableName);

        var eventId = entity.Id.Value;
        var childParameters = new { EventId = eventId, DeletedBy = deletedBy };

        uow.Connection.Execute(
            "UPDATE Meals SET DeletedAt = NOW(), DeletedBy = @DeletedBy WHERE EventId = @EventId AND DeletedAt IS NULL",
            childParameters);
        uow.Connection.Execute(
            "UPDATE Guests SET DeletedAt = NOW(), DeletedBy = @DeletedBy WHERE EventId = @EventId AND DeletedAt IS NULL",
            childParameters);
        uow.Connection.Execute(
            "UPDATE Volunteers SET DeletedAt = NOW(), DeletedBy = @DeletedBy WHERE EventId = @EventId AND DeletedAt IS NULL",
            childParameters);
        uow.Connection.Execute(
            "UPDATE Donations SET DeletedAt = NOW(), DeletedBy = @DeletedBy WHERE EventId = @EventId AND DeletedAt IS NULL",
            childParameters);
    }

    private void PersistChildren(Event entity)
    {
        foreach (var meal in entity.Meals)
            PersistChild<Meal, MealId>(meal, mealMapping);

        foreach (var guest in entity.Guests)
            PersistChild<Guest, GuestId>(guest, guestMapping);

        foreach (var volunteer in entity.Volunteers)
            PersistChild<Volunteer, VolunteerId>(volunteer, volunteerMapping);

        foreach (var donation in entity.Donations)
            PersistChild<Donation, DonationId>(donation, donationMapping);
    }

    private void PersistChild<TEntity, TId>(
        TEntity entity,
        ISqlEntityMapping<TEntity> mapping)
        where TEntity : Entity<TId>
        where TId : ValueObject
    {
        var idValue = (int)((dynamic)entity.Id!).Value;
        if (idValue == 0)
        {
            var id = uow.Connection.ExecuteScalar<int>(
                mapping.InsertSql,
                mapping.ToInsertParameters(entity));
            entity.SetAssignedId((TId)Activator.CreateInstance(typeof(TId), [id])!);
            entity.SetRowVersion(mapping.GetRowVersion(uow.Connection, id));
            return;
        }

        var newRowVersion = uow.Connection.ExecuteScalar<long>(
            mapping.UpdateSql,
            mapping.ToUpdateParameters(entity));

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException(mapping.TableName);

        entity.SetRowVersion(newRowVersion);
    }
}
