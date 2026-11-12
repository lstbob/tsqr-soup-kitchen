using Dapper;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class VolunteerMapping : ISqlEntityMapping<Volunteer>
{
    public string TableName => "Volunteers";
    public string InsertSql => "INSERT INTO Volunteers (EventId, MemberId, Role, Status, HoursScheduled, Notes, CommunityId) VALUES (@EventId, @MemberId, @Role, @Status, @HoursScheduled, @Notes, @CommunityId) RETURNING Id";
    public string UpdateSql => "UPDATE Volunteers SET Role = @Role, Status = @Status, HoursScheduled = @HoursScheduled, Notes = @Notes, CommunityId = @CommunityId WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Volunteers WHERE Id = @Id";

    public async Task<Volunteer?> GetByIdAsync(ISqlConnection db, int id)
    {
        var sql = "SELECT * FROM Volunteers WHERE Id = @Id";
        var entity = await db.QuerySingleOrDefaultAsync<Volunteer>(sql, new { Id = id });
        entity?.SetAssignedId(new VolunteerId(id));
        return entity;
    }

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
        entity.CommunityId
    };
}
