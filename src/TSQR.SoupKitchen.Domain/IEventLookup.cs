namespace TSQR.SoupKitchen.Domain;

public interface IEventLookup
{
    Task<bool> ExistsInCommunityAsync(EventId id, int communityId, CancellationToken cancellationToken = default);
}
