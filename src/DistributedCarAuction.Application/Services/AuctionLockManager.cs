namespace DistributedCarAuction.Application.Services;

using DistributedCarAuction.Application.Interfaces;

public class AuctionLockManager : IAuctionLockManager
{
    private readonly LockManager _lockManager = new();
    
    public SemaphoreSlim GetLock(Guid auctionId) => _lockManager.GetLock(auctionId);
    public void ReleaseLock(Guid auctionId) => _lockManager.ReleaseLock(auctionId);
    public int LockCount => _lockManager.LockCount;
}