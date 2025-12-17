namespace DistributedCarAuction.API.Controllers;

using DistributedCarAuction.API.Authorization;
using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Application.Interfaces;
using DistributedCarAuction.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/auctions")]
[EnableRateLimiting("fixed")]
[ApiKeyRequired]
public class AuctionsController : ControllerBase
{
    private readonly IAuctionService _auctionService;

    public AuctionsController(IAuctionService auctionService)
    {
        _auctionService = auctionService ?? throw new ArgumentNullException(nameof(auctionService));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAuction([FromBody] CreateAuctionRequest request)
    {
        Auction auction = await _auctionService.CreateAuctionAsync(request);
        return CreatedAtAction(nameof(GetAuction), new { id = auction.Id }, auction);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetAuction(Guid id)
    {
        Auction? auction = await _auctionService.GetByIdAsync(id);
        if (auction == null)
            return NotFound();

        return Ok(auction);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAuctions()
    {
        List<Auction> auctions = await _auctionService.GetAllAsync();
        return Ok(auctions);
    }

    [HttpPost("{id}/start")]
    public async Task<IActionResult> StartAuction(Guid id)
    {
        await _auctionService.StartAuctionAsync(id);
        return Ok(new { message = "Auction started successfully" });
    }

    [HttpPost("{id}/close")]
    public async Task<IActionResult> CloseAuction(Guid id)
    {
        await _auctionService.CloseAuctionAsync(id);
        return Ok(new { message = "Auction closed successfully" });
    }
}
