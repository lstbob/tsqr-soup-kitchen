namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class VolunteerMapping : ISqlEntityMapping<Volunteer>
{
    public string TableName => "Volunteers";

    public string InsertSql =>
        "INSERT INTO Volunteers (EventId, MemberId, Role, Status, HoursScheduled, Notes, CommunityId) VALUES (@EventId, @MemberId, @Role, @Status, @HoursScheduled, @Notes, @CommunityId) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, EventId, MemberId, Role, Status, HoursScheduled, Notes, CommunityId,
                 xmin::text::bigint AS RowVersion
            FROM Volunteers
           WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Volunteers
             SET Role = @Role,
                 Status = @Status,
                 HoursScheduled = @HoursScheduled,
                 Notes = @Notes,
                 CommunityId = @CommunityId
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion
         RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Volunteers
             SET DeletedAt = NOW(),
                 DeletedBy = @DeletedBy
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion";

    public async Task<Volunteer?> GetByIdAsync(ISqlConnection db, int id)
    {
        var entity = await db.QuerySingleOrDefaultAsync<Volunteer>(GetByIdSql, new { Id = id });
        entity?.SetAssignedId(new VolunteerId(id));
        return entity;
    }

    public long GetRowVersion(ISqlConnection db, int id) =>
        db.ExecuteScalar<long>(
            $"SELECT xmin::text::bigint FROM {TableName} WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Volunteer entity) => new
    {
        entity.EventId,
        entity.MemberId,
        Role = (int)entity.Role,
        Status = (int)entity.Status,
        entity.HoursScheduled,
        entity.Notes,
        entity.CommunityId
    };

    public object ToUpdateParameters(Volunteer entity) => new
    {
        Id = entity.Id.Value,
        Role = (int)entity.Role,
        Status = (int)entity.Status,
        entity.HoursScheduled,
        entity.Notes,
        entity.CommunityId,
        entity.RowVersion
    };

    public object ToDeleteParameters(Volunteer entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy
    };
}
