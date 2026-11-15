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

        var meals = new List<Meal>();
        var mealIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Meals WHERE EventId = @EventId",
            new { EventId = id.Value });
        foreach (var mealId in mealIds)
        {
            var meal = await mealMapping.GetByIdAsync(uow.Connection, mealId);
            if (meal is not null)
                meals.Add(meal);
        }

        var guests = new List<Guest>();
        var guestIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Guests WHERE EventId = @EventId",
            new { EventId = id.Value });
        foreach (var guestId in guestIds)
        {
            var guest = await guestMapping.GetByIdAsync(uow.Connection, guestId);
            if (guest is not null)
                guests.Add(guest);
        }

        var volunteers = new List<Volunteer>();
        var volunteerIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Volunteers WHERE EventId = @EventId",
            new { EventId = id.Value });
        foreach (var volunteerId in volunteerIds)
        {
            var volunteer = await volunteerMapping.GetByIdAsync(uow.Connection, volunteerId);
            if (volunteer is not null)
                volunteers.Add(volunteer);
        }

        var donations = new List<Donation>();
        var donationIds = await uow.Connection.QueryAsync<int>(
            "SELECT Id FROM Donations WHERE EventId = @EventId",
            new { EventId = id.Value });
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
        entity.MarkCreated();

        PersistChildren(entity);
    }

    public void Update(Event entity)
    {
        uow.Connection.Execute(eventMapping.UpdateSql, eventMapping.ToUpdateParameters(entity));
        PersistChildren(entity);
    }

    public void Delete(Event entity)
    {
        var eventId = entity.Id.Value;
        uow.Connection.Execute("DELETE FROM Meals WHERE EventId = @EventId", new { EventId = eventId });
        uow.Connection.Execute("DELETE FROM Guests WHERE EventId = @EventId", new { EventId = eventId });
        uow.Connection.Execute("DELETE FROM Volunteers WHERE EventId = @EventId", new { EventId = eventId });
        uow.Connection.Execute("DELETE FROM Donations WHERE EventId = @EventId", new { EventId = eventId });
        uow.Connection.Execute(eventMapping.DeleteSql, new { Id = eventId });
    }

    private void PersistChildren(Event entity)
    {
        foreach (var meal in entity.Meals)
        {
            if (meal.Id.Value == 0)
            {
                var id = uow.Connection.ExecuteScalar<int>(
                    mealMapping.InsertSql,
                    mealMapping.ToInsertParameters(meal));
                meal.SetAssignedId(new MealId(id));
            }
            else
            {
                uow.Connection.Execute(mealMapping.UpdateSql, mealMapping.ToUpdateParameters(meal));
            }
        }

        foreach (var guest in entity.Guests)
        {
            if (guest.Id.Value == 0)
            {
                var id = uow.Connection.ExecuteScalar<int>(
                    guestMapping.InsertSql,
                    guestMapping.ToInsertParameters(guest));
                guest.SetAssignedId(new GuestId(id));
            }
            else
            {
                uow.Connection.Execute(guestMapping.UpdateSql, guestMapping.ToUpdateParameters(guest));
            }
        }

        foreach (var volunteer in entity.Volunteers)
        {
            if (volunteer.Id.Value == 0)
            {
                var id = uow.Connection.ExecuteScalar<int>(
                    volunteerMapping.InsertSql,
                    volunteerMapping.ToInsertParameters(volunteer));
                volunteer.SetAssignedId(new VolunteerId(id));
            }
            else
            {
                uow.Connection.Execute(volunteerMapping.UpdateSql, volunteerMapping.ToUpdateParameters(volunteer));
            }
        }

        foreach (var donation in entity.Donations)
        {
            if (donation.Id.Value == 0)
            {
                var id = uow.Connection.ExecuteScalar<int>(
                    donationMapping.InsertSql,
                    donationMapping.ToInsertParameters(donation));
                donation.SetAssignedId(new DonationId(id));
            }
            else
            {
                uow.Connection.Execute(donationMapping.UpdateSql, donationMapping.ToUpdateParameters(donation));
            }
        }
    }
}
