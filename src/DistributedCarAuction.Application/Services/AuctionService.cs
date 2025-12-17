namespace DistributedCarAuction.Application.Services;

using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Application.Interfaces;
using DistributedCarAuction.Domain.Entities;
using DistributedCarAuction.Domain.Enums;
using DistributedCarAuction.Domain.Exceptions;

public class AuctionService : IAuctionService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly INotificationService _notificationService;
    private readonly IBroadcastService _broadcastService;
    private readonly IAuctionLockManager _lockManager;

    /// <summary>
    /// Maximum number of retry attempts for concurrency conflicts.
    /// </summary>
    private const int MaxRetryAttempts = 3;

    /// <summary>
    /// Base delay between retry attempts (will be multiplied for exponential backoff).
    /// </summary>
    private static readonly TimeSpan RetryBaseDelay = TimeSpan.FromMilliseconds(50);

    public AuctionService(
        IUnitOfWorkFactory unitOfWorkFactory,
        INotificationService notificationService,
        IBroadcastService broadcastService,
        IAuctionLockManager lockManager)
    {
        _unitOfWorkFactory = unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _broadcastService = broadcastService ?? throw new ArgumentNullException(nameof(broadcastService));
        _lockManager = lockManager ?? throw new ArgumentNullException(nameof(lockManager));
    }

    public async Task<Auction> CreateAuctionAsync(CreateAuctionRequest request)
    {
        await using IUnitOfWork uow = _unitOfWorkFactory.Create();
        
        Auction auction = new(request.Title, request.Description);
        await uow.Auctions.AddAsync(auction);
        await uow.CommitAsync();
        
        await _broadcastService.BroadcastAuctionAsync(auction);
        
        return auction;
    }

    /// <summary>
    /// Starts an auction, enabling bid acceptance.
    /// Uses Unit of Work for transactional consistency.
    /// Thread-safe: Uses per-auction locking to prevent concurrent state transitions.
    /// Handles concurrency conflicts with automatic retry.
    /// </summary>
    public async Task StartAuctionAsync(Guid auctionId)
    {
        Auction? auction = null;
        AuctionState newState = AuctionState.Created;

        SemaphoreSlim auctionLock = _lockManager.GetLock(auctionId);
        await auctionLock.WaitAsync();
        try
        {
            for (int attempt = 0; attempt < MaxRetryAttempts; attempt++)
            {
                await using IUnitOfWork uow = _unitOfWorkFactory.Create();
                
                try
                {
                    auction = await uow.Auctions.GetByIdAsync(auctionId) 
                        ?? throw new InvalidOperationException($"Auction with ID {auctionId} not found");
                    
                    auction.Start();
                    await uow.Auctions.UpdateAsync(auction);
                    await uow.CommitAsync();
                    
                    newState = auction.State;
                    break; // Success
                }
                catch (ConcurrencyException) when (attempt < MaxRetryAttempts - 1)
                {
                    // UoW is disposed automatically, discarding uncommitted changes
                    await Task.Delay(RetryBaseDelay * (int)Math.Pow(2, attempt));
                }
            }
        }
        finally
        {
            auctionLock.Release();
        }

        // Send notifications outside the lock to minimize lock hold time
        if (auction != null)
        {
            await _notificationService.NotifyAuctionStateChanged(auctionId, newState);
            await _broadcastService.BroadcastAuctionAsync(auction);
        }
    }

    /// <summary>
    /// Closes an auction, preventing further bids.
    /// Uses Unit of Work for transactional consistency.
    /// Thread-safe: Uses per-auction locking to prevent concurrent state transitions.
    /// Handles concurrency conflicts with automatic retry.
    /// Releases the auction lock after closing (cleanup).
    /// </summary>
    public async Task CloseAuctionAsync(Guid auctionId)
    {
        Auction? auction = null;
        AuctionState newState = AuctionState.Active;

        SemaphoreSlim auctionLock = _lockManager.GetLock(auctionId);
        await auctionLock.WaitAsync();
        try
        {
            for (int attempt = 0; attempt < MaxRetryAttempts; attempt++)
            {
                await using IUnitOfWork uow = _unitOfWorkFactory.Create();
                
                try
                {
                    auction = await uow.Auctions.GetByIdAsync(auctionId) 
                        ?? throw new InvalidOperationException($"Auction with ID {auctionId} not found");
                    
                    auction.End();
                    await uow.Auctions.UpdateAsync(auction);
                    await uow.CommitAsync();
                    
                    newState = auction.State;
                    break; // Success
                }
                catch (ConcurrencyException) when (attempt < MaxRetryAttempts - 1)
                {
                    // UoW is disposed automatically, discarding uncommitted changes
                    await Task.Delay(RetryBaseDelay * (int)Math.Pow(2, attempt));
                }
            }
        }
        finally
        {
            auctionLock.Release();
        }

        // Send notifications outside the lock to minimize lock hold time
        if (auction != null)
        {
            await _notificationService.NotifyAuctionStateChanged(auctionId, newState);
            await _broadcastService.BroadcastAuctionAsync(auction);
            
            // Clean up the lock for this ended auction
            // The lock manager will handle this gracefully even if called multiple times
            _lockManager.ReleaseLock(auctionId);
        }
    }

    public async Task<Auction?> GetByIdAsync(Guid auctionId)
    {
        await using IUnitOfWork uow = _unitOfWorkFactory.Create();
        return await uow.Auctions.GetByIdAsync(auctionId);
    }

    public async Task<List<Auction>> GetAllAsync()
    {
        await using IUnitOfWork uow = _unitOfWorkFactory.Create();
        return await uow.Auctions.GetAllAsync();
    }
}
