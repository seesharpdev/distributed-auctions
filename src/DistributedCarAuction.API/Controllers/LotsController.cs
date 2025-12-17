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
[Route("api/lots")]
[EnableRateLimiting("fixed")]
[ApiKeyRequired]
public class LotsController : ControllerBase
{
    private readonly ILotService _lotService;

    public LotsController(ILotService lotService)
    {
        _lotService = lotService ?? throw new ArgumentNullException(nameof(lotService));
    }

    [HttpPost]
    public async Task<IActionResult> CreateLot([FromBody] CreateLotRequest request)
    {
        Result<Lot> result = await _lotService.CreateLotAsync(request);
        return result.ToCreatedResult(this, nameof(GetLot), lot => new { id = lot.Id });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetLot(Guid id)
    {
        Result<Lot> result = await _lotService.GetByIdAsync(id);
        return result.ToActionResult(this);
    }

    [HttpPost("bids")]
    [EnableRateLimiting("bids")]
    public async Task<IActionResult> PlaceBid([FromBody] BidRequest request)
    {
        // BidResult is already a result-like type with Success/Message
        BidResult result = await _lotService.PlaceBidAsync(request);
        
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpGet("{id}/highest-bid")]
    public async Task<IActionResult> GetHighestBid(Guid id)
    {
        Result<decimal> result = await _lotService.GetHighestBidAsync(id);
        
        if (result.IsFailure)
            return result.ToActionResult(this);

        return Ok(new { lotId = id, highestBid = result.Value });
    }

    [HttpGet("{id}/winner")]
    public async Task<IActionResult> GetWinner(Guid id)
    {
        Result<Guid?> result = await _lotService.GetWinnerAsync(id);
        
        if (result.IsFailure)
            return result.ToActionResult(this);

        Guid? winnerId = result.Value;
        
        if (winnerId == null)
            return Ok(new { lotId = id, winner = (Guid?)null, message = "No winner yet or reserve not met" });

        return Ok(new { lotId = id, winner = winnerId });
    }
}
