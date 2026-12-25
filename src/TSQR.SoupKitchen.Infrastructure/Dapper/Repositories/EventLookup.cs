namespace TSQR.SoupKitchen.Infrastructure.Dapper.Repositories;

public sealed class EventLookup(ISqlUnitOfWork uow) : IEventLookup
{
    public async Task<bool> ExistsInCommunityAsync(
        EventId id,
        int communityId,
        CancellationToken cancellationToken = default)
    {
        var found = await uow.Connection.QuerySingleOrDefaultAsync<int?>(
            "SELECT Id FROM Events WHERE Id = @Id AND CommunityId = @CommunityId AND DeletedAt IS NULL FOR SHARE",
            new { Id = id.Value, CommunityId = communityId });
        return found.HasValue;
    }
}
