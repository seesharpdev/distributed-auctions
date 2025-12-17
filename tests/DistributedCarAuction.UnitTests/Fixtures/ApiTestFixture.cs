namespace DistributedCarAuction.UnitTests.Fixtures;

using AutoFixture;
using AutoFixture.AutoMoq;
using DistributedCarAuction.API.Authorization;
using DistributedCarAuction.API.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Shared fixture for API-layer tests (middleware, filters, controllers).
/// Provides pre-configured mocks and helper methods for HTTP context creation.
/// </summary>
public class ApiTestFixture : IDisposable
{
    public IFixture Fixture { get; }
    
    // Configuration values
    public const string TestApiKey = "test-api-key-12345";
    public const string TestPartnerId = "TestPartner1";
    public const string TestPartnerKey = "partner1-secret-key-12345";
    public const string TestPartner2Id = "TestPartner2";
    public const string TestPartner2Key = "partner2-secret-key-67890";

    public ApiTestFixture()
    {
        Fixture = new Fixture().Customize(new AutoMoqCustomization { ConfigureMembers = true });
    }

    #region ApiKeyAuthorizationFilter Helpers

    /// <summary>
    /// Creates an ApiKeyAuthorizationFilter with specified configuration.
    /// </summary>
    public ApiKeyAuthorizationFilter CreateApiKeyFilter(
        string? configuredKey = TestApiKey,
        bool isDevelopment = false,
        bool allowAnonymousInDevelopment = false)
    {
        Dictionary<string, string?> configValues = new();
        
        if (configuredKey != null)
            configValues["ApiKey"] = configuredKey;
        
        if (allowAnonymousInDevelopment)
            configValues["Security:AllowAnonymousInDevelopment"] = "true";

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues!)
            .Build();

        Mock<IWebHostEnvironment> environmentMock = new();
        environmentMock.Setup(e => e.EnvironmentName)
            .Returns(isDevelopment ? "Development" : "Production");

        return new ApiKeyAuthorizationFilter(configuration, environmentMock.Object);
    }

    #endregion

    #region PartnerApiKeyAuthorizationFilter Helpers

    /// <summary>
    /// Creates a PartnerApiKeyAuthorizationFilter with default test partners.
    /// </summary>
    public PartnerApiKeyAuthorizationFilter CreatePartnerFilter(bool includePartners = true)
    {
        Dictionary<string, string?> configValues = new();
        
        if (includePartners)
        {
            configValues[$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey;
            configValues[$"Partners:{TestPartnerId}:Description"] = "Test Partner 1";
            configValues[$"Partners:{TestPartner2Id}:ApiKey"] = TestPartner2Key;
            configValues[$"Partners:{TestPartner2Id}:Description"] = "Test Partner 2";
        }

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues!)
            .Build();

        Mock<ILogger<PartnerApiKeyAuthorizationFilter>> loggerMock = new();

        return new PartnerApiKeyAuthorizationFilter(configuration, loggerMock.Object);
    }

    #endregion

    #region GlobalExceptionMiddleware Helpers

    /// <summary>
    /// Creates a GlobalExceptionMiddleware that throws the specified exception.
    /// </summary>
    public GlobalExceptionMiddleware CreateExceptionMiddleware(
        Exception? exceptionToThrow,
        bool isDevelopment = false)
    {
        Mock<IHostEnvironment> environmentMock = new();
        environmentMock.Setup(e => e.EnvironmentName)
            .Returns(isDevelopment ? "Development" : "Production");

        Mock<ILogger<GlobalExceptionMiddleware>> loggerMock = new();

        RequestDelegate next = exceptionToThrow != null
            ? _ => throw exceptionToThrow
            : _ => Task.CompletedTask;

        return new GlobalExceptionMiddleware(next, loggerMock.Object, environmentMock.Object);
    }

    #endregion

    #region HttpContext Helpers

    /// <summary>
    /// Creates an AuthorizationFilterContext with optional API key header.
    /// </summary>
    public AuthorizationFilterContext CreateAuthContext(string? apiKey = null)
    {
        DefaultHttpContext httpContext = new();
        
        if (apiKey != null)
            httpContext.Request.Headers["X-Api-Key"] = apiKey;

        ActionContext actionContext = new(
            httpContext,
            new RouteData(),
            new ActionDescriptor());

        return new AuthorizationFilterContext(
            actionContext,
            new List<IFilterMetadata>());
    }

    /// <summary>
    /// Creates an AuthorizationFilterContext with AllowAnonymous attribute.
    /// </summary>
    public AuthorizationFilterContext CreateAuthContextWithAllowAnonymous()
    {
        DefaultHttpContext httpContext = new();

        ActionDescriptor actionDescriptor = new()
        {
            EndpointMetadata = new List<object> { new AllowAnonymousAttribute() }
        };

        ActionContext actionContext = new(
            httpContext,
            new RouteData(),
            actionDescriptor);

        return new AuthorizationFilterContext(
            actionContext,
            new List<IFilterMetadata>());
    }

    /// <summary>
    /// Creates an AuthorizationFilterContext with partner headers.
    /// </summary>
    public AuthorizationFilterContext CreatePartnerAuthContext(
        string? partnerId = null, 
        string? partnerKey = null)
    {
        DefaultHttpContext httpContext = new();
        
        if (partnerId != null)
            httpContext.Request.Headers["X-Partner-Id"] = partnerId;
        
        if (partnerKey != null)
            httpContext.Request.Headers["X-Partner-Key"] = partnerKey;

        ActionContext actionContext = new(
            httpContext,
            new RouteData(),
            new ActionDescriptor());

        return new AuthorizationFilterContext(
            actionContext,
            new List<IFilterMetadata>());
    }

    /// <summary>
    /// Creates a DefaultHttpContext with a MemoryStream body for reading responses.
    /// </summary>
    public DefaultHttpContext CreateHttpContextWithBody(string? path = null, string? traceId = null)
    {
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();
        
        if (path != null)
            context.Request.Path = path;
        
        if (traceId != null)
            context.TraceIdentifier = traceId;
        
        return context;
    }

    #endregion

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Collection definition for API tests that share the same fixture.
/// </summary>
[CollectionDefinition("ApiTests")]
public class ApiTestCollection : ICollectionFixture<ApiTestFixture>
{
}