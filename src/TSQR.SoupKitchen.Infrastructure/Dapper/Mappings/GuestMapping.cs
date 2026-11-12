using Dapper;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class GuestMapping : ISqlEntityMapping<Guest>
{
    public string TableName => "Guests";
    public string InsertSql => "INSERT INTO Guests (EventId, Name, ContactInfo, GuestCount, Status, RegisteredAt, CommunityId) VALUES (@EventId, @Name, @ContactInfo, @GuestCount, @Status, @RegisteredAt, @CommunityId) RETURNING Id";
    public string UpdateSql => "UPDATE Guests SET Name = @Name, ContactInfo = @ContactInfo, GuestCount = @GuestCount, Status = @Status, CommunityId = @CommunityId WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Guests WHERE Id = @Id";

    public async Task<Guest?> GetByIdAsync(ISqlConnection db, int id)
    {
        var sql = "SELECT * FROM Guests WHERE Id = @Id";
        var entity = await db.QuerySingleOrDefaultAsync<Guest>(sql, new { Id = id });
        entity?.SetAssignedId(new GuestId(id));
        return entity;
    }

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
        entity.CommunityId
    };
}
