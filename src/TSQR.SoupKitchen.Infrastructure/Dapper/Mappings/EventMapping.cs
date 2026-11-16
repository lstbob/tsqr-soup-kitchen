namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class EventMapping : ISqlEntityMapping<Event>
{
    public string TableName => "Events";

    public string InsertSql =>
        "INSERT INTO Events (Name, Description, EventDate, Location, Status, MaxGuests, CommunityId, CreatedAt) VALUES (@Name, @Description, @EventDate, @Location, @Status, @MaxGuests, @CommunityId, @CreatedAt) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, Name, Description, EventDate, Location, Status, MaxGuests, CommunityId, CreatedAt,
                 xmin::text::bigint AS RowVersion
            FROM Events
           WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Events
             SET Name = @Name,
                 Description = @Description,
                 EventDate = @EventDate,
                 Location = @Location,
                 Status = @Status,
                 MaxGuests = @MaxGuests,
                 CommunityId = @CommunityId
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion
         RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Events
             SET DeletedAt = NOW(),
                 DeletedBy = @DeletedBy
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion";

    public async Task<Event?> GetByIdAsync(ISqlConnection db, int id)
    {
        var entity = await db.QuerySingleOrDefaultAsync<Event>(GetByIdSql, new { Id = id });
        entity?.SetAssignedId(new EventId(id));
        return entity;
    }

    public long GetRowVersion(ISqlConnection db, int id) =>
        db.ExecuteScalar<long>(
            $"SELECT xmin::text::bigint FROM {TableName} WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Event entity) => new
    {
        entity.Name,
        entity.Description,
        entity.EventDate,
        entity.Location,
        Status = (int)entity.Status,
        entity.MaxGuests,
        entity.CommunityId,
        entity.CreatedAt
    };

    public object ToUpdateParameters(Event entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.Description,
        entity.EventDate,
        entity.Location,
        Status = (int)entity.Status,
        entity.MaxGuests,
        entity.CommunityId,
        entity.RowVersion
    };

    public object ToDeleteParameters(Event entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy
    };
}
