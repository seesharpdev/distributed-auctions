namespace DistributedCarAuction.API.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// API Key authorization filter.
/// Validates X-Api-Key header against configured key.
/// 
/// Security features:
/// - Fail closed: Requires API key in production (unless explicitly disabled)
/// - Constant-time comparison: Prevents timing attacks
/// </summary>
public class ApiKeyAuthorizationFilter : IAuthorizationFilter
{
    private const string ApiKeyHeaderName = "X-Api-Key";
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public ApiKeyAuthorizationFilter(IConfiguration configuration, IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Skip if endpoint has [AllowAnonymous]
        if (context.ActionDescriptor.EndpointMetadata.Any(m => m is AllowAnonymousAttribute))
            return;

        string? providedKey = context.HttpContext.Request.Headers[ApiKeyHeaderName];
        string? configuredKey = _configuration["ApiKey"];

        // Check if API key authentication should be enforced
        bool requireApiKey = ShouldRequireApiKey();

        if (string.IsNullOrEmpty(configuredKey))
        {
            if (requireApiKey)
            {
                // Fail closed: No API key configured but required
                context.Result = new StatusCodeResult(503); // Service Unavailable
                return;
            }
            
            // Development mode with explicit opt-out - allow all
            return;
        }

        // API key is configured - always enforce it
        if (string.IsNullOrEmpty(providedKey))
        {
            context.Result = new UnauthorizedObjectResult(new 
            { 
                error = "Missing API key",
                header = ApiKeyHeaderName
            });
            return;
        }

        // Use constant-time comparison to prevent timing attacks
        if (!ConstantTimeEquals(providedKey, configuredKey))
        {
            context.Result = new UnauthorizedObjectResult(new 
            { 
                error = "Invalid API key",
                header = ApiKeyHeaderName
            });
            return;
        }
    }

    /// <summary>
    /// Determines if API key should be required.
    /// - Production: Always required (fail closed)
    /// - Development: Required unless explicitly disabled via config
    /// </summary>
    private bool ShouldRequireApiKey()
    {
        // Always require in production
        if (_environment.IsProduction())
            return true;

        // In development, can be disabled via config for testing
        bool allowAnonymousInDev = _configuration.GetValue<bool>("Security:AllowAnonymousInDevelopment");
        return !allowAnonymousInDev;
    }

    /// <summary>
    /// Constant-time string comparison to prevent timing attacks.
    /// </summary>
    private static bool ConstantTimeEquals(string a, string b)
    {
        byte[] aBytes = Encoding.UTF8.GetBytes(a);
        byte[] bBytes = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}
