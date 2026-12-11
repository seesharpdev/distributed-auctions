namespace DistributedAuctions.Application.Interfaces;

using DistributedAuctions.Application.Common;
using DistributedAuctions.Application.DTOs;
using DistributedAuctions.Domain.Entities;

public interface IVehicleService
{
    /// <summary>
    /// Creates a new vehicle.
    /// Returns failure if validation fails.
    /// </summary>
    Task<Result<Vehicle>> CreateVehicleAsync(CreateVehicleRequest request);

    /// <summary>
    /// Searches for vehicles matching the filter.
    /// </summary>
    Task<Result<List<Vehicle>>> SearchAsync(SearchFilter searchFilter);

    /// <summary>
    /// Gets a vehicle by ID.
    /// Returns failure with NOT_FOUND if vehicle doesn't exist.
    /// </summary>
    Task<Result<Vehicle>> GetByIdAsync(Guid vehicleId);
}
