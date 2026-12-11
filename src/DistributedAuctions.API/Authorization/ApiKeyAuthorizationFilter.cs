namespace DistributedAuctions.API.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// API Key authorization filter.
/// Validates X-Api-Key header against configured key.
///
/// Security features:
/// - Fail closed: Requires API key in all environments
/// - Constant-time comparison: Prevents timing attacks
/// </summary>
public class ApiKeyAuthorizationFilter : IAuthorizationFilter
{
    private const string ApiKeyHeaderName = "X-Api-Key";
    private readonly IConfiguration _configuration;

    public ApiKeyAuthorizationFilter(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Skip if endpoint has [AllowAnonymous]
        if (context.ActionDescriptor.EndpointMetadata.Any(m => m is AllowAnonymousAttribute))
            return;

        string? providedKey = context.HttpContext.Request.Headers[ApiKeyHeaderName];
        string? configuredKey = _configuration["ApiKey"];

        // Fail closed: No API key configured means reject all requests
        if (string.IsNullOrEmpty(configuredKey))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                error = "API key not configured",
                message = "Set the ApiKey via user-secrets or environment variable"
            });
            return;
        }

        // API key is configured - enforce it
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
    /// Constant-time string comparison to prevent timing attacks.
    /// Uses SHA-256 hashing to normalize lengths before comparison,
    /// as FixedTimeEquals returns early for unequal lengths.
    /// </summary>
    private static bool ConstantTimeEquals(string a, string b)
    {
        byte[] aHash = SHA256.HashData(Encoding.UTF8.GetBytes(a));
        byte[] bHash = SHA256.HashData(Encoding.UTF8.GetBytes(b));
        return CryptographicOperations.FixedTimeEquals(aHash, bHash);
    }
}
