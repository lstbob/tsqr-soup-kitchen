namespace TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

public sealed class VolunteerShiftRepository(ISqlUnitOfWork uow, ISqlEntityMapping<VolunteerShift> mapping)
    : SqlRepository<VolunteerShift, VolunteerId>(uow, mapping), IVolunteerShiftRepository
{
    public async Task<bool> HasActiveSignUpAsync(
        EventId eventId,
        int memberId,
        int communityId,
        CancellationToken cancellationToken = default)
    {
        var id = await Database.QuerySingleOrDefaultAsync<int?>(
            "SELECT Id FROM Volunteers WHERE EventId = @EventId AND MemberId = @MemberId AND CommunityId = @CommunityId AND Status <> 3 AND DeletedAt IS NULL LIMIT 1",
            new { EventId = eventId.Value, MemberId = memberId, CommunityId = communityId });
        return id is not null;
    }

    public async Task<bool> TryAddAsync(VolunteerShift shift, CancellationToken cancellationToken = default)
    {
        var id = await Database.QuerySingleOrDefaultAsync<int?>(
            "INSERT INTO Volunteers (EventId, MemberId, Role, Status, HoursScheduled, Notes, CommunityId) VALUES (@EventId, @MemberId, @Role, @Status, @HoursScheduled, @Notes, @CommunityId) ON CONFLICT (EventId, MemberId) WHERE Status <> 3 AND DeletedAt IS NULL DO NOTHING RETURNING Id",
            new
            {
                shift.EventId,
                shift.MemberId,
                Role = (int)shift.Role,
                Status = (int)shift.Status,
                shift.HoursScheduled,
                shift.Notes,
                shift.CommunityId
            });
        if (id is null)
            return false;

        shift.SetAssignedId(new VolunteerId(id.Value));
        shift.SetRowVersion(await Database.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Volunteers WHERE Id = @Id",
            new { Id = id.Value }));
        return true;
    }
}
