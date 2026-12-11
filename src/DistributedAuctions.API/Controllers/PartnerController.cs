namespace DistributedAuctions.API.Controllers;

using System.Diagnostics;
using DistributedAuctions.API.Authorization;
using DistributedAuctions.API.DTOs;
using DistributedAuctions.Application.DTOs;
using DistributedAuctions.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

/// <summary>
/// Partner API - Allows external auction platforms to place bids.
/// Partners receive auction events by consuming from Kafka topic "auction-events".
/// 
/// Authentication: Partners must provide X-Partner-Id and X-Partner-Key headers.
/// Partner credentials are configured in appsettings.json under "Partners" section.
/// </summary>
[ApiController]
[Route("api/partners")]
[EnableRateLimiting("partner")]
[PartnerApiKeyRequired]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
public class PartnerController : ControllerBase
{
    private readonly ILotService _lotService;
    private readonly ILogger<PartnerController> _logger;

    public PartnerController(
        ILotService lotService,
        ILogger<PartnerController> logger)
    {
        _lotService = lotService ?? throw new ArgumentNullException(nameof(lotService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Place a bid through partner API.
    /// The partner is authenticated via X-Partner-Id and X-Partner-Key headers.
    /// </summary>
    [HttpPost("bids")]
    [ProducesResponseType(typeof(BidResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BidResult), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PlaceBidAsPartner([FromBody] PartnerBidRequest request)
    {
        // Get authenticated partner ID from the authorization filter
        string? authenticatedPartnerId = HttpContext.Items["PartnerId"] as string;
        
        // Verify the partner ID in the request matches the authenticated partner
        // This prevents partners from spoofing other partner IDs
        if (!string.Equals(request.PartnerId, authenticatedPartnerId, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Partner ID mismatch - Authenticated: {AuthenticatedPartnerId}, Requested: {RequestedPartnerId}",
                authenticatedPartnerId, request.PartnerId);
            
            string traceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            ApiError error = ApiError.BadRequest(
                "The Partner ID in the request body must match your authenticated Partner ID",
                traceId,
                HttpContext.Request.Path);
            error = error with { ErrorCode = "PARTNER_ID_MISMATCH" };
            
            return BadRequest(error);
        }

        _logger.LogInformation(
            "Partner bid received - PartnerId: {PartnerId}, LotId: {LotId}, Amount: {Amount}",
            authenticatedPartnerId, request.LotId, request.Amount);

        BidRequest bidRequest = new(request.LotId, request.BidderId, request.Amount);
        BidResult result = await _lotService.PlaceBidAsync(bidRequest);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Get partner information (for testing authentication).
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetPartnerInfo()
    {
        string? partnerId = HttpContext.Items["PartnerId"] as string;
        
        return Ok(new
        {
            partnerId = partnerId,
            message = "Partner authenticated successfully"
        });
    }
}
