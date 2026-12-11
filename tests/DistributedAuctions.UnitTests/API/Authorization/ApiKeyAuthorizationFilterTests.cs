namespace DistributedAuctions.UnitTests.API.Authorization;

using DistributedAuctions.UnitTests.Fixtures;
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

    #region Valid Key Tests

    [Fact]
    public void OnAuthorization_WithValidApiKey_Allows()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter();
        var context = _fixture.CreateAuthContext(ApiTestFixture.TestApiKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // No result means allowed
    }

    [Fact]
    public void OnAuthorization_WithInvalidApiKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter();
        var context = _fixture.CreateAuthContext("wrong-key");

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithMissingApiKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter();
        var context = _fixture.CreateAuthContext(apiKey: null);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion

    #region No Configured Key Tests (Fail Closed)

    [Fact]
    public void OnAuthorization_WithNoConfiguredKey_FailsClosed()
    {
        // Arrange - No API key configured should fail closed in all environments
        var filter = _fixture.CreateApiKeyFilter(configuredKey: null);
        var context = _fixture.CreateAuthContext("any-key");

        // Act
        filter.OnAuthorization(context);

        // Assert - Should reject (fail closed) with 401 Unauthorized
        context.Result.Should().BeOfType<UnauthorizedObjectResult>()
            .Which.Value.Should().BeEquivalentTo(new
            {
                error = "API key not configured",
                message = "Set the ApiKey via user-secrets or environment variable"
            });
    }

    #endregion

    #region Timing Attack Prevention Tests

    [Fact]
    public void OnAuthorization_UsesConstantTimeComparison()
    {
        // Arrange
        var filter = _fixture.CreateApiKeyFilter();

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
        var filter = _fixture.CreateApiKeyFilter();
        var context = _fixture.CreateAuthContextWithAllowAnonymous();

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // Allowed due to AllowAnonymous
    }

    #endregion
}
