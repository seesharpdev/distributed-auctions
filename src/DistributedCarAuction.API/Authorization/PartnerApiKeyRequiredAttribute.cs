namespace DistributedCarAuction.API.Authorization;

using Microsoft.AspNetCore.Mvc.Filters;

/// <summary>
/// Marks a controller/action as requiring partner API key authentication.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class PartnerApiKeyRequiredAttribute : Attribute, IFilterFactory
{
    public bool IsReusable => true;

    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider)
    {
        IConfiguration configuration = serviceProvider.GetRequiredService<IConfiguration>();
        ILogger<PartnerApiKeyAuthorizationFilter> logger = 
            serviceProvider.GetRequiredService<ILogger<PartnerApiKeyAuthorizationFilter>>();
        return new PartnerApiKeyAuthorizationFilter(configuration, logger);
    }
}