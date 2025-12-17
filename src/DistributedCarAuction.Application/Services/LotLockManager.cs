namespace DistributedCarAuction.Application.Services;

using DistributedCarAuction.Application.Interfaces;

public class LotLockManager : ILotLockManager
{
    private readonly LockManager _lockManager = new();
    
    public SemaphoreSlim GetLock(Guid lotId) => _lockManager.GetLock(lotId);
    public void ReleaseLock(Guid lotId) => _lockManager.ReleaseLock(lotId);
    public int LockCount => _lockManager.LockCount;
}