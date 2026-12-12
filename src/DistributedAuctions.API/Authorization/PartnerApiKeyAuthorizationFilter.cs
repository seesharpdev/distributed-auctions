namespace DistributedAuctions.API.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Authorization filter for partner API endpoints.
/// Validates X-Partner-Key header against configured partner keys.
/// Partners are identified by X-Partner-Id header.
/// </summary>
public class PartnerApiKeyAuthorizationFilter : IAuthorizationFilter
{
    private const string PartnerIdHeaderName = "X-Partner-Id";
    private const string PartnerKeyHeaderName = "X-Partner-Key";
    private readonly IConfiguration _configuration;
    private readonly ILogger<PartnerApiKeyAuthorizationFilter> _logger;

    public PartnerApiKeyAuthorizationFilter(
        IConfiguration configuration,
        ILogger<PartnerApiKeyAuthorizationFilter> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        string? partnerId = context.HttpContext.Request.Headers[PartnerIdHeaderName];
        string? partnerKey = context.HttpContext.Request.Headers[PartnerKeyHeaderName];

        // Check if partner authentication is configured
        IConfigurationSection partnersSection = _configuration.GetSection("Partners");
        if (!partnersSection.Exists() || !partnersSection.GetChildren().Any())
        {
            // No partners configured - reject all partner requests in production
            // This is "fail closed" behavior
            _logger.LogWarning("Partner authentication attempted but no partners are configured");
            context.Result = new UnauthorizedObjectResult(new
            {
                error = "Partner API is not configured",
                message = "Contact administrator to register as a partner"
            });
            return;
        }

        // Validate partner ID is provided
        if (string.IsNullOrEmpty(partnerId))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                error = "Missing partner identification",
                requiredHeaders = new[] { PartnerIdHeaderName, PartnerKeyHeaderName }
            });
            return;
        }

        // Validate partner key is provided
        if (string.IsNullOrEmpty(partnerKey))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                error = "Missing partner API key",
                requiredHeaders = new[] { PartnerIdHeaderName, PartnerKeyHeaderName }
            });
            return;
        }

        // Look up the configured key for this partner
        string? configuredKey = _configuration[$"Partners:{partnerId}:ApiKey"];

        if (string.IsNullOrEmpty(configuredKey))
        {
            _logger.LogWarning("Unknown partner attempted access: {PartnerId}", partnerId);
            context.Result = new UnauthorizedObjectResult(new
            {
                error = "Unknown partner",
                partnerId = partnerId
            });
            return;
        }

        // Use constant-time comparison to prevent timing attacks
        if (!ConstantTimeEquals(partnerKey, configuredKey))
        {
            _logger.LogWarning("Invalid API key for partner: {PartnerId}", partnerId);
            context.Result = new UnauthorizedObjectResult(new
            {
                error = "Invalid partner API key",
                partnerId = partnerId
            });
            return;
        }

        // Store partner ID in HttpContext for use by controllers
        context.HttpContext.Items["PartnerId"] = partnerId;
        
        _logger.LogDebug("Partner authenticated successfully: {PartnerId}", partnerId);
    }

    /// <summary>
    /// Constant-time string comparison to prevent timing attacks.
    /// Uses SHA-256 hashing before FixedTimeEquals to prevent early return on length mismatch.
    /// </summary>
    private static bool ConstantTimeEquals(string a, string b)
    {
        byte[] aHash = SHA256.HashData(Encoding.UTF8.GetBytes(a));
        byte[] bHash = SHA256.HashData(Encoding.UTF8.GetBytes(b));
        return CryptographicOperations.FixedTimeEquals(aHash, bHash);
    }
}