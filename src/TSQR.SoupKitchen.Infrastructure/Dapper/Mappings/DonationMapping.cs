namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class DonationMapping : ISqlEntityMapping<Donation>
{
    public string TableName => "Donations";

    public string InsertSql =>
        "INSERT INTO Donations (EventId, DonorName, Item, Quantity, DonationDate, Notes, CommunityId) VALUES (@EventId, @DonorName, @Item, @Quantity, @DonationDate, @Notes, @CommunityId) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, EventId, DonorName, Item, Quantity, DonationDate, Notes, CommunityId,
                 xmin::text::bigint AS RowVersion
            FROM Donations
           WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Donations
             SET DonorName = @DonorName,
                 Item = @Item,
                 Quantity = @Quantity,
                 Notes = @Notes,
                 CommunityId = @CommunityId
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion
         RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Donations
             SET DeletedAt = NOW(),
                 DeletedBy = @DeletedBy
           WHERE Id = @Id
             AND DeletedAt IS NULL
             AND xmin::text::bigint = @RowVersion";

    public async Task<Donation?> GetByIdAsync(ISqlConnection db, int id)
    {
        var entity = await db.QuerySingleOrDefaultAsync<Donation>(GetByIdSql, new { Id = id });
        entity?.SetAssignedId(new DonationId(id));
        return entity;
    }

    public long GetRowVersion(ISqlConnection db, int id) =>
        db.ExecuteScalar<long>(
            $"SELECT xmin::text::bigint FROM {TableName} WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Donation entity) => new
    {
        entity.EventId,
        entity.DonorName,
        entity.Item,
        entity.Quantity,
        entity.DonationDate,
        entity.Notes,
        entity.CommunityId
    };

    public object ToUpdateParameters(Donation entity) => new
    {
        Id = entity.Id.Value,
        entity.DonorName,
        entity.Item,
        entity.Quantity,
        entity.Notes,
        entity.CommunityId,
        entity.RowVersion
    };

    public object ToDeleteParameters(Donation entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy
    };
}
