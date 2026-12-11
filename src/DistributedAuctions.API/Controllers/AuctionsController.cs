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
[Route("api/auctions")]
[EnableRateLimiting("fixed")]
[ApiKeyRequired]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
public class AuctionsController : ControllerBase
{
    private readonly IAuctionService _auctionService;

    public AuctionsController(IAuctionService auctionService)
    {
        _auctionService = auctionService ?? throw new ArgumentNullException(nameof(auctionService));
    }

    [HttpPost]
    [ProducesResponseType(typeof(Auction), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAuction([FromBody] CreateAuctionRequest request)
    {
        Result<Auction> result = await _auctionService.CreateAuctionAsync(request);
        return result.ToCreatedResult(this, nameof(GetAuction), auction => new { id = auction.Id });
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Auction), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuction(Guid id)
    {
        Result<Auction> result = await _auctionService.GetByIdAsync(id);
        return result.ToActionResult(this);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<Auction>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAuctions()
    {
        Result<List<Auction>> result = await _auctionService.GetAllAsync();
        return result.ToActionResult(this);
    }

    [HttpPost("{id}/start")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartAuction(Guid id)
    {
        Result result = await _auctionService.StartAuctionAsync(id);
        return result.ToActionResult(this, new { message = "Auction started successfully" });
    }

    [HttpPost("{id}/close")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CloseAuction(Guid id)
    {
        Result result = await _auctionService.CloseAuctionAsync(id);
        return result.ToActionResult(this, new { message = "Auction closed successfully" });
    }
}
