namespace DistributedCarAuction.Application.Interfaces;

public interface ILotLockManager
{
    SemaphoreSlim GetLock(Guid lotId);
    void ReleaseLock(Guid lotId);
    int LockCount { get; }
}

