namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class GuestMapping : ISqlEntityMapping<Guest>
{
    public string TableName => "Guests";

    public string InsertSql =>
        "INSERT INTO Guests (EventId, Name, ContactInfo, GuestCount, Status, RegisteredAt, CommunityId) VALUES (@EventId, @Name, @ContactInfo, @GuestCount, @Status, @RegisteredAt, @CommunityId) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, EventId, Name, ContactInfo, GuestCount, Status, RegisteredAt, CommunityId,
                 xmin::text::bigint AS RowVersion
            FROM Guests
           WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Guests
             SET Name = @Name,
                 ContactInfo = @ContactInfo,
                 GuestCount = @GuestCount,
                 Status = @Status,
                 CommunityId = @CommunityId
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion
         RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Guests
             SET DeletedAt = NOW(),
                 DeletedBy = @DeletedBy
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion";

    public async Task<Guest?> GetByIdAsync(ISqlConnection db, int id)
    {
        var entity = await db.QuerySingleOrDefaultAsync<Guest>(GetByIdSql, new { Id = id });
        entity?.SetAssignedId(new GuestId(id));
        return entity;
    }

    public long GetRowVersion(ISqlConnection db, int id) =>
        db.ExecuteScalar<long>(
            $"SELECT xmin::text::bigint FROM {TableName} WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Guest entity) => new
    {
        entity.EventId,
        entity.Name,
        entity.ContactInfo,
        entity.GuestCount,
        Status = (int)entity.Status,
        entity.RegisteredAt,
        entity.CommunityId
    };

    public object ToUpdateParameters(Guest entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.ContactInfo,
        entity.GuestCount,
        Status = (int)entity.Status,
        entity.CommunityId,
        entity.RowVersion
    };

    public object ToDeleteParameters(Guest entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy
    };
}
