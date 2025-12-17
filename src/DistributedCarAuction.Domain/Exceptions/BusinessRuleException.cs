namespace DistributedCarAuction.Domain.Exceptions;

/// <summary>
/// Exception thrown when a business rule is violated.
/// Maps to HTTP 400 Bad Request or 422 Unprocessable Entity.
/// </summary>
public class BusinessRuleException : DomainException
{
    public BusinessRuleException(string errorCode, string message)
        : base(errorCode, message) { }

    public BusinessRuleException(string errorCode, string message, Exception innerException)
        : base(errorCode, message, innerException) { }
}

/// <summary>
/// Exception thrown when an auction state transition is invalid.
/// </summary>
public class InvalidAuctionStateException : BusinessRuleException
{
    public Guid AuctionId { get; }
    public string CurrentState { get; }
    public string AttemptedOperation { get; }

    public InvalidAuctionStateException(Guid auctionId, string currentState, string attemptedOperation)
        : base("INVALID_AUCTION_STATE", 
            $"Cannot {attemptedOperation} auction {auctionId}. Current state: {currentState}.")
    {
        AuctionId = auctionId;
        CurrentState = currentState;
        AttemptedOperation = attemptedOperation;
    }
}

/// <summary>
/// Exception thrown when a bid violates business rules.
/// </summary>
public class InvalidBidException : BusinessRuleException
{
    public Guid LotId { get; }
    public decimal AttemptedAmount { get; }
    public string Reason { get; }

    public InvalidBidException(Guid lotId, decimal attemptedAmount, string reason)
        : base("INVALID_BID", $"Invalid bid of {attemptedAmount:C} on lot {lotId}: {reason}")
    {
        LotId = lotId;
        AttemptedAmount = attemptedAmount;
        Reason = reason;
    }
}

/// <summary>
/// Exception thrown when attempting to add a lot to an auction in an invalid state.
/// </summary>
public class CannotAddLotException : BusinessRuleException
{
    public Guid AuctionId { get; }
    public string AuctionState { get; }

    public CannotAddLotException(Guid auctionId, string auctionState)
        : base("CANNOT_ADD_LOT", 
            $"Cannot add lot to auction {auctionId}. Auction state must be 'Created' but is '{auctionState}'.")
    {
        AuctionId = auctionId;
        AuctionState = auctionState;
    }
}

/// <summary>
/// Exception thrown when attempting to start an auction without lots.
/// </summary>
public class AuctionHasNoLotsException : BusinessRuleException
{
    public Guid AuctionId { get; }

    public AuctionHasNoLotsException(Guid auctionId)
        : base("AUCTION_HAS_NO_LOTS", $"Cannot start auction {auctionId} without any lots.")
    {
        AuctionId = auctionId;
    }
}