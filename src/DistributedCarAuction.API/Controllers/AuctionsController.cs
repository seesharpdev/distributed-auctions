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
        Result<Auction> result = await _auctionService.CreateAuctionAsync(request);
        return result.ToCreatedResult(this, nameof(GetAuction), auction => new { id = auction.Id });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetAuction(Guid id)
    {
        Result<Auction> result = await _auctionService.GetByIdAsync(id);
        return result.ToActionResult(this);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAuctions()
    {
        Result<List<Auction>> result = await _auctionService.GetAllAsync();
        return result.ToActionResult(this);
    }

    [HttpPost("{id}/start")]
    public async Task<IActionResult> StartAuction(Guid id)
    {
        Result result = await _auctionService.StartAuctionAsync(id);
        return result.ToActionResult(this, new { message = "Auction started successfully" });
    }

    [HttpPost("{id}/close")]
    public async Task<IActionResult> CloseAuction(Guid id)
    {
        Result result = await _auctionService.CloseAuctionAsync(id);
        return result.ToActionResult(this, new { message = "Auction closed successfully" });
    }
}
