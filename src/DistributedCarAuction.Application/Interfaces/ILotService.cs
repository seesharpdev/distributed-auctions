namespace DistributedCarAuction.Application.Interfaces;

using DistributedCarAuction.Application.Common;
using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Domain.Entities;

public interface ILotService
{
    /// <summary>
    /// Creates a new lot in an auction.
    /// Returns failure if auction or vehicle not found, or auction in invalid state.
    /// </summary>
    Task<Result<Lot>> CreateLotAsync(CreateLotRequest request);

    /// <summary>
    /// Places a bid on a lot.
    /// Returns BidResult which already follows the Result pattern semantically.
    /// </summary>
    Task<BidResult> PlaceBidAsync(BidRequest request);

    /// <summary>
    /// Gets the highest bid amount for a lot.
    /// Returns failure if lot not found.
    /// </summary>
    Task<Result<decimal>> GetHighestBidAsync(Guid lotId);

    /// <summary>
    /// Gets the winning bidder ID for a lot.
    /// Returns null winner if reserve not met or no valid bids.
    /// Returns failure if lot not found.
    /// </summary>
    Task<Result<Guid?>> GetWinnerAsync(Guid lotId);

    /// <summary>
    /// Gets a lot by ID.
    /// Returns failure with NOT_FOUND if lot doesn't exist.
    /// </summary>
    Task<Result<Lot>> GetByIdAsync(Guid lotId);
}
