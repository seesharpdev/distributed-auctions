namespace DistributedCarAuction.API.Controllers;

using DistributedCarAuction.API.Authorization;
using DistributedCarAuction.API.Extensions;
using DistributedCarAuction.Application.Common;
using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Application.Interfaces;
using DistributedCarAuction.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/vehicles")]
[EnableRateLimiting("fixed")]
[ApiKeyRequired]
public class VehiclesController : ControllerBase
{
    private readonly IVehicleService _vehicleService;

    public VehiclesController(IVehicleService vehicleService)
    {
        _vehicleService = vehicleService ?? throw new ArgumentNullException(nameof(vehicleService));
    }

    [HttpPost]
    public async Task<IActionResult> CreateVehicle([FromBody] CreateVehicleRequest request)
    {
        Result<Vehicle> result = await _vehicleService.CreateVehicleAsync(request);
        return result.ToCreatedResult(this, nameof(GetVehicle), vehicle => new { id = vehicle.Id });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVehicle(Guid id)
    {
        Result<Vehicle> result = await _vehicleService.GetByIdAsync(id);
        return result.ToActionResult(this);
    }

    [HttpPost("search")]
    public async Task<IActionResult> SearchVehicles([FromBody] SearchFilter filter)
    {
        Result<List<Vehicle>> result = await _vehicleService.SearchAsync(filter);
        return result.ToActionResult(this);
    }
}
