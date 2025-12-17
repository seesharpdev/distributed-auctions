namespace DistributedCarAuction.Application.Services;

using DistributedCarAuction.Application.Common;
using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Application.Interfaces;
using DistributedCarAuction.Application.Interfaces.Repositories;
using DistributedCarAuction.Domain.Entities;
using DistributedCarAuction.Domain.Enums;

public class VehicleService : IVehicleService
{
    private readonly IVehicleRepository _vehicleRepository;

    public VehicleService(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository ?? throw new ArgumentNullException(nameof(vehicleRepository));
    }

    public async Task<Result<Vehicle>> CreateVehicleAsync(CreateVehicleRequest request)
    {
        // Validate required fields
        if (string.IsNullOrWhiteSpace(request.Make))
            return Error.Validation("Vehicle make is required.");
        
        if (string.IsNullOrWhiteSpace(request.Model))
            return Error.Validation("Vehicle model is required.");
        
        if (string.IsNullOrWhiteSpace(request.VIN))
            return Error.Validation("Vehicle VIN is required.");
        
        if (request.Year < 1900 || request.Year > DateTime.Now.Year + 1)
            return Error.Validation($"Invalid year: {request.Year}");

        try
        {
            Vehicle vehicle = request.VehicleType switch
            {
                VehicleType.Sedan => new Sedan(
                    request.Make,
                    request.Model,
                    request.Year,
                    request.VIN,
                    request.Mileage,
                    request.Color,
                    GetAttribute<int>(request.AdditionalAttributes, "NumberOfDoors", 4),
                    GetAttribute<bool>(request.AdditionalAttributes, "HasSunroof", false)
                ),
                VehicleType.SUV => new SUV(
                    request.Make,
                    request.Model,
                    request.Year,
                    request.VIN,
                    request.Mileage,
                    request.Color,
                    GetAttribute<int>(request.AdditionalAttributes, "SeatingCapacity", 5),
                    GetAttribute<bool>(request.AdditionalAttributes, "HasFourWheelDrive", false),
                    GetAttribute<decimal>(request.AdditionalAttributes, "CargoCapacityLiters", 0m)
                ),
                VehicleType.Truck => new Truck(
                    request.Make,
                    request.Model,
                    request.Year,
                    request.VIN,
                    request.Mileage,
                    request.Color,
                    GetAttribute<decimal>(request.AdditionalAttributes, "LoadCapacityKg", 0m),
                    GetAttribute<int>(request.AdditionalAttributes, "BedLengthCm", 0),
                    GetAttribute<bool>(request.AdditionalAttributes, "HasFourWheelDrive", false)
                ),
                _ => throw new ArgumentException($"Unsupported vehicle type: {request.VehicleType}")
            };

            Vehicle createdVehicle = await _vehicleRepository.AddAsync(vehicle);
            return createdVehicle;
        }
        catch (ArgumentException ex)
        {
            return Error.Validation(ex.Message);
        }
        catch (Exception ex)
        {
            return Error.Internal($"Failed to create vehicle: {ex.Message}");
        }
    }

    public async Task<Result<List<Vehicle>>> SearchAsync(SearchFilter searchFilter)
    {
        List<Vehicle> allVehicles = await _vehicleRepository.GetAllAsync();

        List<Vehicle> filtered = allVehicles.Where(v =>
            (!searchFilter.VehicleType.HasValue || v.VehicleType == searchFilter.VehicleType.Value) &&
            (string.IsNullOrEmpty(searchFilter.Make) || v.Make.Contains(searchFilter.Make, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(searchFilter.Model) || v.Model.Contains(searchFilter.Model, StringComparison.OrdinalIgnoreCase)) &&
            (!searchFilter.MinYear.HasValue || v.Year >= searchFilter.MinYear.Value) &&
            (!searchFilter.MaxYear.HasValue || v.Year <= searchFilter.MaxYear.Value) &&
            (!searchFilter.MaxMileage.HasValue || v.Mileage <= searchFilter.MaxMileage.Value) &&
            (string.IsNullOrEmpty(searchFilter.Color) || v.Color.Equals(searchFilter.Color, StringComparison.OrdinalIgnoreCase))
        ).ToList();

        return filtered;
    }

    public async Task<Result<Vehicle>> GetByIdAsync(Guid vehicleId)
    {
        Vehicle? vehicle = await _vehicleRepository.GetByIdAsync(vehicleId);
        
        if (vehicle == null)
            return Error.NotFound("Vehicle", vehicleId);
        
        return vehicle;
    }

    private T GetAttribute<T>(Dictionary<string, object>? attributes, string key, T defaultValue)
    {
        if (attributes == null || !attributes.TryGetValue(key, out var value))
            return defaultValue;

        try
        {
            return (T)Convert.ChangeType(value, typeof(T));
        }
        catch
        {
            return defaultValue;
        }
    }
}