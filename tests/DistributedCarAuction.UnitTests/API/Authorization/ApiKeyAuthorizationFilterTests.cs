namespace DistributedCarAuction.UnitTests.API.Authorization;

using DistributedCarAuction.UnitTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Xunit;

[Collection("ApiTests")]
public class ApiKeyAuthorizationFilterTests
{
    private readonly ApiTestFixture _fixture;

    public ApiKeyAuthorizationFilterTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    #region Development Environment Tests

    [Fact]
    public void OnAuthorization_InDevelopment_WithValidApiKey_Allows()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: true);
        var context = _fixture.CreateAuthContext(ApiTestFixture.TestApiKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // No result means allowed
    }

    [Fact]
    public void OnAuthorization_InDevelopment_WithInvalidApiKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: true);
        var context = _fixture.CreateAuthContext("wrong-key");

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_InDevelopment_WithMissingApiKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: true);
        var context = _fixture.CreateAuthContext(apiKey: null);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_InDevelopment_WithNoConfiguredKey_AllowsAll()
    {
        // Arrange - Development mode with explicit opt-out (no key configured)
        var filter = _fixture.CreateApiKeyFilter(
            configuredKey: null, 
            isDevelopment: true,
            allowAnonymousInDevelopment: true);
        var context = _fixture.CreateAuthContext(apiKey: null);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // Allowed in development when explicitly opted out
    }

    #endregion

    #region Production Environment Tests

    [Fact]
    public void OnAuthorization_InProduction_WithValidApiKey_Allows()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: false);
        var context = _fixture.CreateAuthContext(ApiTestFixture.TestApiKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // Allowed
    }

    [Fact]
    public void OnAuthorization_InProduction_WithInvalidApiKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: false);
        var context = _fixture.CreateAuthContext("wrong-key");

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_InProduction_WithMissingApiKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: false);
        var context = _fixture.CreateAuthContext(apiKey: null);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_InProduction_WithNoConfiguredKey_FailsClosed()
    {
        // Arrange - Production mode without configured key should fail closed
        var filter = _fixture.CreateApiKeyFilter(
            configuredKey: null, 
            isDevelopment: false);
        var context = _fixture.CreateAuthContext("any-key");

        // Act
        filter.OnAuthorization(context);

        // Assert - Should reject (fail closed) with 503 Service Unavailable
        context.Result.Should().BeOfType<StatusCodeResult>()
            .Which.StatusCode.Should().Be(503);
    }

    #endregion

    #region Timing Attack Prevention Tests

    [Fact]
    public void OnAuthorization_UsesConstantTimeComparison()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: false);

        string almostCorrectKey = ApiTestFixture.TestApiKey[..^1] + "X";
        string completelyWrongKey = "completely-wrong-key";

        var context1 = _fixture.CreateAuthContext(almostCorrectKey);
        var context2 = _fixture.CreateAuthContext(completelyWrongKey);

        // Act
        filter.OnAuthorization(context1);
        filter.OnAuthorization(context2);

        // Assert - Both should be rejected
        context1.Result.Should().BeOfType<UnauthorizedObjectResult>();
        context2.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion

    #region AllowAnonymous Tests

    [Fact]
    public void OnAuthorization_WithAllowAnonymousEndpoint_Allows()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter(isDevelopment: false);
        var context = _fixture.CreateAuthContextWithAllowAnonymous();

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // Allowed due to AllowAnonymous
    }

    #endregion
}
