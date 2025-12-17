namespace DistributedCarAuction.API.Controllers;

using DistributedCarAuction.API.Authorization;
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
        Lot lot = await _lotService.CreateLotAsync(request);
        return CreatedAtAction(nameof(GetLot), new { id = lot.Id }, lot);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetLot(Guid id)
    {
        Lot? lot = await _lotService.GetByIdAsync(id);
        if (lot == null)
            return NotFound();

        return Ok(lot);
    }

    [HttpPost("bids")]
    [EnableRateLimiting("bids")]
    public async Task<IActionResult> PlaceBid([FromBody] BidRequest request)
    {
        BidResult result = await _lotService.PlaceBidAsync(request);
        
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpGet("{id}/highest-bid")]
    public async Task<IActionResult> GetHighestBid(Guid id)
    {
        decimal highestBid = await _lotService.GetHighestBidAsync(id);
        return Ok(new { lotId = id, highestBid });
    }

    [HttpGet("{id}/winner")]
    public async Task<IActionResult> GetWinner(Guid id)
    {
        Guid? winnerId = await _lotService.GetWinnerAsync(id);
        
        if (winnerId == null)
            return Ok(new { lotId = id, winner = (Guid?)null, message = "No winner yet or reserve not met" });

        return Ok(new { lotId = id, winner = winnerId });
    }
}
