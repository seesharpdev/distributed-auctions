namespace DistributedCarAuction.Application.Interfaces;

/// <summary>
/// Singleton lock managers for different entity types.
/// Registered as singletons in DI to share locks across service instances.
/// </summary>
public interface IAuctionLockManager
{
    SemaphoreSlim GetLock(Guid auctionId);
    void ReleaseLock(Guid auctionId);
    int LockCount { get; }
}