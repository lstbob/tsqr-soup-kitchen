using Dapper;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class VolunteerMapping : ISqlEntityMapping<Volunteer>
{
    public string TableName => "Volunteers";
    public string InsertSql => "INSERT INTO Volunteers (EventId, MemberId, Role, Status, HoursScheduled, Notes) VALUES (@EventId, @MemberId, @Role, @Status, @HoursScheduled, @Notes) RETURNING Id";
    public string UpdateSql => "UPDATE Volunteers SET Role = @Role, Status = @Status, HoursScheduled = @HoursScheduled, Notes = @Notes WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Volunteers WHERE Id = @Id";

    public async Task<Volunteer?> GetByIdAsync(ISqlConnection db, int id)
    {
        var sql = "SELECT * FROM Volunteers WHERE Id = @Id";
        return await db.QuerySingleOrDefaultAsync<Volunteer>(sql, new { Id = id });
    }

    public object ToInsertParameters(Volunteer entity) => new
    {
        entity.EventId,
        entity.MemberId,
        Role = (int)entity.Role,
        Status = (int)entity.Status,
        entity.HoursScheduled,
        entity.Notes
    };

    public object ToUpdateParameters(Volunteer entity) => new
    {
        Id = entity.Id.Value,
        Role = (int)entity.Role,
        Status = (int)entity.Status,
        entity.HoursScheduled,
        entity.Notes
    };
}
