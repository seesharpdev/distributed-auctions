namespace DistributedCarAuction.Application.Interfaces;

using DistributedCarAuction.Application.Common;
using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Domain.Entities;

public interface IAuctionService
{
    /// <summary>
    /// Creates a new auction.
    /// </summary>
    Task<Result<Auction>> CreateAuctionAsync(CreateAuctionRequest request);

    /// <summary>
    /// Starts an auction, enabling bid acceptance.
    /// Returns failure if auction not found or in invalid state.
    /// </summary>
    Task<Result> StartAuctionAsync(Guid auctionId);

    /// <summary>
    /// Closes an auction, preventing further bids.
    /// Returns failure if auction not found or in invalid state.
    /// </summary>
    Task<Result> CloseAuctionAsync(Guid auctionId);

    /// <summary>
    /// Gets an auction by ID.
    /// Returns failure with NOT_FOUND if auction doesn't exist.
    /// </summary>
    Task<Result<Auction>> GetByIdAsync(Guid auctionId);

    /// <summary>
    /// Gets all auctions.
    /// </summary>
    Task<Result<List<Auction>>> GetAllAsync();
}