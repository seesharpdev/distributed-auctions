namespace DistributedAuctions.Application.Interfaces;

using DistributedAuctions.Application.Common;
using DistributedAuctions.Application.DTOs;
using DistributedAuctions.Domain.Entities;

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
    Task<BidResult> PlaceBidAsync(Guid lotId, Guid bidderId, decimal amount);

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
