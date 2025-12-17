namespace DistributedCarAuction.Application.Services;

using DistributedCarAuction.Application.Common;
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

    public async Task<Result<Auction>> CreateAuctionAsync(CreateAuctionRequest request)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Title))
            return Error.Validation("Auction title is required.");

        try
        {
            await using IUnitOfWork uow = _unitOfWorkFactory.Create();
            
            Auction auction = new(request.Title, request.Description);
            await uow.Auctions.AddAsync(auction);
            await uow.CommitAsync();
            
            await _broadcastService.BroadcastAuctionAsync(auction);
            
            return auction;
        }
        catch (Exception ex)
        {
            return Error.Internal($"Failed to create auction: {ex.Message}");
        }
    }

    /// <summary>
    /// Starts an auction, enabling bid acceptance.
    /// Uses Unit of Work for transactional consistency.
    /// Thread-safe: Uses per-auction locking to prevent concurrent state transitions.
    /// Handles concurrency conflicts with automatic retry.
    /// </summary>
    public async Task<Result> StartAuctionAsync(Guid auctionId)
    {
        Auction? auction = null;
        AuctionState newState = AuctionState.Created;
        Error? error = null;

        SemaphoreSlim auctionLock = _lockManager.GetLock(auctionId);
        await auctionLock.WaitAsync();
        try
        {
            for (int attempt = 0; attempt < MaxRetryAttempts; attempt++)
            {
                await using IUnitOfWork uow = _unitOfWorkFactory.Create();
                
                try
                {
                    auction = await uow.Auctions.GetByIdAsync(auctionId);
                    if (auction == null)
                        return Result.Failure(Error.NotFound("Auction", auctionId));
                    
                    auction.Start();
                    await uow.Auctions.UpdateAsync(auction);
                    await uow.CommitAsync();
                    
                    newState = auction.State;
                    break; // Success
                }
                catch (InvalidOperationException ex)
                {
                    // Business rule violation (e.g., "Cannot start auction without lots")
                    return Result.Failure(Error.InvalidState(ex.Message));
                }
                catch (ConcurrencyException) when (attempt < MaxRetryAttempts - 1)
                {
                    // UoW is disposed automatically, discarding uncommitted changes
                    await Task.Delay(RetryBaseDelay * (int)Math.Pow(2, attempt));
                }
                catch (ConcurrencyException)
                {
                    error = Error.Conflict("The auction was modified by another request. Please try again.");
                }
            }
        }
        finally
        {
            auctionLock.Release();
        }

        if (error != null)
            return Result.Failure(error);

        // Send notifications outside the lock to minimize lock hold time
        if (auction != null)
        {
            await _notificationService.NotifyAuctionStateChanged(auctionId, newState);
            await _broadcastService.BroadcastAuctionAsync(auction);
        }

        return Result.Success();
    }

    /// <summary>
    /// Closes an auction, preventing further bids.
    /// Uses Unit of Work for transactional consistency.
    /// Thread-safe: Uses per-auction locking to prevent concurrent state transitions.
    /// Handles concurrency conflicts with automatic retry.
    /// Releases the auction lock after closing (cleanup).
    /// </summary>
    public async Task<Result> CloseAuctionAsync(Guid auctionId)
    {
        Auction? auction = null;
        AuctionState newState = AuctionState.Active;
        Error? error = null;

        SemaphoreSlim auctionLock = _lockManager.GetLock(auctionId);
        await auctionLock.WaitAsync();
        try
        {
            for (int attempt = 0; attempt < MaxRetryAttempts; attempt++)
            {
                await using IUnitOfWork uow = _unitOfWorkFactory.Create();
                
                try
                {
                    auction = await uow.Auctions.GetByIdAsync(auctionId);
                    if (auction == null)
                        return Result.Failure(Error.NotFound("Auction", auctionId));
                    
                    auction.End();
                    await uow.Auctions.UpdateAsync(auction);
                    await uow.CommitAsync();
                    
                    newState = auction.State;
                    break; // Success
                }
                catch (InvalidOperationException ex)
                {
                    // Business rule violation (e.g., "Cannot end auction from Created state")
                    return Result.Failure(Error.InvalidState(ex.Message));
                }
                catch (ConcurrencyException) when (attempt < MaxRetryAttempts - 1)
                {
                    // UoW is disposed automatically, discarding uncommitted changes
                    await Task.Delay(RetryBaseDelay * (int)Math.Pow(2, attempt));
                }
                catch (ConcurrencyException)
                {
                    error = Error.Conflict("The auction was modified by another request. Please try again.");
                }
            }
        }
        finally
        {
            auctionLock.Release();
        }

        if (error != null)
            return Result.Failure(error);

        // Send notifications outside the lock to minimize lock hold time
        if (auction != null)
        {
            await _notificationService.NotifyAuctionStateChanged(auctionId, newState);
            await _broadcastService.BroadcastAuctionAsync(auction);
            
            // Clean up the lock for this ended auction
            _lockManager.ReleaseLock(auctionId);
        }

        return Result.Success();
    }

    public async Task<Result<Auction>> GetByIdAsync(Guid auctionId)
    {
        await using IUnitOfWork uow = _unitOfWorkFactory.Create();
        Auction? auction = await uow.Auctions.GetByIdAsync(auctionId);
        
        if (auction == null)
            return Error.NotFound("Auction", auctionId);
        
        return auction;
    }

    public async Task<Result<List<Auction>>> GetAllAsync()
    {
        await using IUnitOfWork uow = _unitOfWorkFactory.Create();
        List<Auction> auctions = await uow.Auctions.GetAllAsync();
        return auctions;
    }
}
