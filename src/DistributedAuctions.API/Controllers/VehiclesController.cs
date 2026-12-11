namespace DistributedAuctions.API.Controllers;

using DistributedAuctions.API.Authorization;
using DistributedAuctions.API.DTOs;
using DistributedAuctions.API.Extensions;
using DistributedAuctions.Application.Common;
using DistributedAuctions.Application.DTOs;
using DistributedAuctions.Application.Interfaces;
using DistributedAuctions.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/vehicles")]
[EnableRateLimiting("fixed")]
[ApiKeyRequired]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
public class VehiclesController : ControllerBase
{
    private readonly IVehicleService _vehicleService;

    public VehiclesController(IVehicleService vehicleService)
    {
        _vehicleService = vehicleService ?? throw new ArgumentNullException(nameof(vehicleService));
    }

    [HttpPost]
    [ProducesResponseType(typeof(Vehicle), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateVehicle([FromBody] CreateVehicleRequest request)
    {
        Result<Vehicle> result = await _vehicleService.CreateVehicleAsync(request);
        return result.ToCreatedResult(this, nameof(GetVehicle), vehicle => new { id = vehicle.Id });
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Vehicle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVehicle(Guid id)
    {
        Result<Vehicle> result = await _vehicleService.GetByIdAsync(id);
        return result.ToActionResult(this);
    }

    [HttpPost("search")]
    [ProducesResponseType(typeof(List<Vehicle>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchVehicles([FromBody] SearchFilter filter)
    {
        Result<List<Vehicle>> result = await _vehicleService.SearchAsync(filter);
        return result.ToActionResult(this);
    }
}
