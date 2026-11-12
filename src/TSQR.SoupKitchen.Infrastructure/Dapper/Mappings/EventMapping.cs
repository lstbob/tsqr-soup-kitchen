using Dapper;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class EventMapping : ISqlEntityMapping<Event>
{
    public string TableName => "Events";
    public string InsertSql => "INSERT INTO Events (Name, Description, EventDate, Location, Status, MaxGuests, CommunityId, CreatedAt) VALUES (@Name, @Description, @EventDate, @Location, @Status, @MaxGuests, @CommunityId, @CreatedAt) RETURNING Id";
    public string UpdateSql => "UPDATE Events SET Name = @Name, Description = @Description, EventDate = @EventDate, Location = @Location, Status = @Status, MaxGuests = @MaxGuests, CommunityId = @CommunityId WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Events WHERE Id = @Id";

    public async Task<Event?> GetByIdAsync(ISqlConnection db, int id)
    {
        var sql = "SELECT * FROM Events WHERE Id = @Id";
        var entity = await db.QuerySingleOrDefaultAsync<Event>(sql, new { Id = id });
        entity?.SetAssignedId(new EventId(id));
        return entity;
    }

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
        entity.CommunityId
    };
}
