namespace DistributedCarAuction.Application.Services;

using System.Collections.Concurrent;

/// <summary>
/// Manages per-entity locks for thread-safe operations.
/// Provides automatic cleanup of locks for completed entities to prevent memory leaks.
/// 
/// Usage:
/// - Call GetLock() to obtain a lock for an entity
/// - Call ReleaseLock() when the entity is no longer active (e.g., auction ended)
/// - Periodic cleanup removes locks that haven't been used recently
/// </summary>
public class LockManager
{
    private readonly ConcurrentDictionary<Guid, LockEntry> _locks = new();
    private readonly TimeSpan _lockExpiry;
    private readonly Timer _cleanupTimer;

    /// <summary>
    /// Creates a new LockManager with automatic cleanup.
    /// </summary>
    /// <param name="lockExpiryMinutes">How long to keep unused locks (default: 60 minutes)</param>
    /// <param name="cleanupIntervalMinutes">How often to run cleanup (default: 10 minutes)</param>
    public LockManager(int lockExpiryMinutes = 60, int cleanupIntervalMinutes = 10)
    {
        _lockExpiry = TimeSpan.FromMinutes(lockExpiryMinutes);
        
        // Schedule periodic cleanup
        _cleanupTimer = new Timer(
            _ => CleanupExpiredLocks(),
            null,
            TimeSpan.FromMinutes(cleanupIntervalMinutes),
            TimeSpan.FromMinutes(cleanupIntervalMinutes));
    }

    /// <summary>
    /// Gets or creates a lock for the specified entity ID.
    /// Updates last access time for cleanup tracking.
    /// </summary>
    public SemaphoreSlim GetLock(Guid entityId)
    {
        LockEntry entry = _locks.GetOrAdd(entityId, _ => new LockEntry());
        entry.LastAccessed = DateTime.UtcNow;
        return entry.Semaphore;
    }

    /// <summary>
    /// Explicitly releases a lock for an entity that is no longer active.
    /// Call this when an auction ends or a lot is removed.
    /// </summary>
    public void ReleaseLock(Guid entityId)
    {
        if (_locks.TryRemove(entityId, out LockEntry? entry))
        {
            // Dispose the semaphore if no one is waiting
            if (entry.Semaphore.CurrentCount == 1)
            {
                entry.Semaphore.Dispose();
            }
        }
    }

    /// <summary>
    /// Removes locks that haven't been accessed within the expiry period.
    /// Called automatically by the cleanup timer.
    /// </summary>
    private void CleanupExpiredLocks()
    {
        DateTime cutoff = DateTime.UtcNow - _lockExpiry;
        
        foreach (var kvp in _locks)
        {
            if (kvp.Value.LastAccessed < cutoff)
            {
                // Only remove if the lock is not held
                if (kvp.Value.Semaphore.CurrentCount == 1)
                {
                    if (_locks.TryRemove(kvp.Key, out LockEntry? entry))
                    {
                        entry.Semaphore.Dispose();
                    }
                }
            }
        }
    }

    /// <summary>
    /// Gets the current number of tracked locks (for monitoring/diagnostics).
    /// </summary>
    public int LockCount => _locks.Count;

    private sealed class LockEntry
    {
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
        public DateTime LastAccessed { get; set; } = DateTime.UtcNow;
    }
}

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

public interface ILotLockManager
{
    SemaphoreSlim GetLock(Guid lotId);
    void ReleaseLock(Guid lotId);
    int LockCount { get; }
}

public class AuctionLockManager : IAuctionLockManager
{
    private readonly LockManager _lockManager = new();
    
    public SemaphoreSlim GetLock(Guid auctionId) => _lockManager.GetLock(auctionId);
    public void ReleaseLock(Guid auctionId) => _lockManager.ReleaseLock(auctionId);
    public int LockCount => _lockManager.LockCount;
}

public class LotLockManager : ILotLockManager
{
    private readonly LockManager _lockManager = new();
    
    public SemaphoreSlim GetLock(Guid lotId) => _lockManager.GetLock(lotId);
    public void ReleaseLock(Guid lotId) => _lockManager.ReleaseLock(lotId);
    public int LockCount => _lockManager.LockCount;
}

