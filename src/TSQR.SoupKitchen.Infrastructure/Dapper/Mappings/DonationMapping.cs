using Dapper;

namespace TSQR.SoupKitchen.Infrastructure.Dapper.Mappings;

public sealed class DonationMapping : ISqlEntityMapping<Donation>
{
    public string TableName => "Donations";
    public string InsertSql => "INSERT INTO Donations (EventId, DonorName, Item, Quantity, DonationDate, Notes, CommunityId) VALUES (@EventId, @DonorName, @Item, @Quantity, @DonationDate, @Notes, @CommunityId) RETURNING Id";
    public string UpdateSql => "UPDATE Donations SET DonorName = @DonorName, Item = @Item, Quantity = @Quantity, Notes = @Notes, CommunityId = @CommunityId WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Donations WHERE Id = @Id";

    public async Task<Donation?> GetByIdAsync(ISqlConnection db, int id)
    {
        var sql = "SELECT * FROM Donations WHERE Id = @Id";
        var entity = await db.QuerySingleOrDefaultAsync<Donation>(sql, new { Id = id });
        entity?.SetAssignedId(new DonationId(id));
        return entity;
    }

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
        entity.CommunityId
    };
}
