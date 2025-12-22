namespace DistributedCarAuction.Domain.Exceptions;

/// <summary>
/// Exception thrown when a requested entity cannot be found.
/// Maps to HTTP 404 Not Found.
/// </summary>
public class EntityNotFoundException : DomainException
{
    public override int HttpStatusCode => 404;

    public string EntityType { get; }
    public Guid EntityId { get; }

    public EntityNotFoundException(string entityType, Guid entityId)
        : base("ENTITY_NOT_FOUND", $"{entityType} with ID {entityId} was not found.")
    {
        EntityType = entityType;
        EntityId = entityId;
    }

    public EntityNotFoundException(string entityType, Guid entityId, Exception innerException)
        : base("ENTITY_NOT_FOUND", $"{entityType} with ID {entityId} was not found.", innerException)
    {
        EntityType = entityType;
        EntityId = entityId;
    }
}

/// <summary>
/// Exception thrown when an auction cannot be found.
/// </summary>
public class AuctionNotFoundException : EntityNotFoundException
{
    public AuctionNotFoundException(Guid auctionId) 
        : base("Auction", auctionId) { }
}

/// <summary>
/// Exception thrown when a lot cannot be found.
/// </summary>
public class LotNotFoundException : EntityNotFoundException
{
    public LotNotFoundException(Guid lotId) 
        : base("Lot", lotId) { }
}

/// <summary>
/// Exception thrown when a vehicle cannot be found.
/// </summary>
public class VehicleNotFoundException : EntityNotFoundException
{
    public VehicleNotFoundException(Guid vehicleId) 
        : base("Vehicle", vehicleId) { }
}