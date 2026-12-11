namespace DistributedAuctions.API.Controllers;

using System.Diagnostics;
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
[Route("api/lots")]
[EnableRateLimiting("fixed")]
[ApiKeyRequired]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
public class LotsController : ControllerBase
{
    private readonly ILotService _lotService;

    public LotsController(ILotService lotService)
    {
        _lotService = lotService ?? throw new ArgumentNullException(nameof(lotService));
    }

    [HttpPost]
    [ProducesResponseType(typeof(Lot), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateLot([FromBody] CreateLotRequest request)
    {
        Result<Lot> result = await _lotService.CreateLotAsync(request);
        return result.ToCreatedResult(this, nameof(GetLot), lot => new { id = lot.Id });
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Lot), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLot(Guid id)
    {
        Result<Lot> result = await _lotService.GetByIdAsync(id);
        return result.ToActionResult(this);
    }

    [HttpPost("bids")]
    [EnableRateLimiting("bids")]
    [ProducesResponseType(typeof(BidResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BidResult), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> PlaceBid([FromBody] BidRequest request)
    {
        // Get bidder identity from X-Bidder-Id header (not authentication - just identification)
        // Anyone with a valid API key can set any X-Bidder-Id value
        if (!Request.Headers.TryGetValue("X-Bidder-Id", out var bidderIdHeader) ||
            !Guid.TryParse(bidderIdHeader.FirstOrDefault(), out Guid bidderId))
        {
            string traceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            ApiError error = ApiError.BadRequest(
                "X-Bidder-Id header is required and must be a valid GUID",
                traceId,
                HttpContext.Request.Path);
            error = error with { ErrorCode = "MISSING_BIDDER_ID" };

            return BadRequest(error);
        }

        // BidResult is already a result-like type with Success/Message
        BidResult result = await _lotService.PlaceBidAsync(request.LotId, bidderId, request.Amount);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpGet("{id}/highest-bid")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHighestBid(Guid id)
    {
        Result<decimal> result = await _lotService.GetHighestBidAsync(id);
        
        if (result.IsFailure)
            return result.ToActionResult(this);

        return Ok(new { lotId = id, highestBid = result.Value });
    }

    [HttpGet("{id}/winner")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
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
