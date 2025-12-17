namespace DistributedCarAuction.UnitTests.API.Middleware;

using DistributedCarAuction.API.DTOs;
using DistributedCarAuction.Domain.Exceptions;
using DistributedCarAuction.UnitTests.Fixtures;
using FluentAssertions;
using System.Text.Json;
using Xunit;

[Collection("ApiTests")]
public class GlobalExceptionMiddlewareTests
{
    private readonly ApiTestFixture _fixture;
    private readonly JsonSerializerOptions _jsonOptions;

    public GlobalExceptionMiddlewareTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
        _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    }

    #region EntityNotFoundException Tests

    [Fact]
    public async Task InvokeAsync_WithEntityNotFoundException_Returns404()
    {
        // Arrange
        Guid entityId = Guid.NewGuid();
        var exception = new AuctionNotFoundException(entityId);
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(404);
        context.Response.ContentType.Should().Be("application/problem+json");

        var error = await ReadResponseAsync(context);
        error.Should().NotBeNull();
        error!.Status.Should().Be(404);
        error.Title.Should().Be("Not Found");
        error.Detail.Should().Contain(entityId.ToString());
    }

    [Fact]
    public async Task InvokeAsync_WithLotNotFoundException_Returns404()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();
        var exception = new LotNotFoundException(lotId);
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(404);
        
        var error = await ReadResponseAsync(context);
        error!.Detail.Should().Contain("Lot");
        error.Detail.Should().Contain(lotId.ToString());
    }

    #endregion

    #region ConcurrencyException Tests

    [Fact]
    public async Task InvokeAsync_WithConcurrencyException_Returns409()
    {
        // Arrange
        Guid entityId = Guid.NewGuid();
        var exception = new ConcurrencyException("Auction", entityId, 1, 2);
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(409);
        
        var error = await ReadResponseAsync(context);
        error.Should().NotBeNull();
        error!.Status.Should().Be(409);
        error.Title.Should().Be("Conflict");
    }

    [Fact]
    public async Task InvokeAsync_WithConcurrencyException_InProduction_HidesDetails()
    {
        // Arrange
        var exception = new ConcurrencyException("Auction", Guid.NewGuid(), 1, 2);
        var middleware = _fixture.CreateExceptionMiddleware(exception, isDevelopment: false);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        var error = await ReadResponseAsync(context);
        error!.Detail.Should().NotContain("version"); // Production hides version details
        error.Detail.Should().Contain("retry");
    }

    #endregion

    #region BusinessRuleException Tests

    [Fact]
    public async Task InvokeAsync_WithBusinessRuleException_Returns400()
    {
        // Arrange
        var exception = new InvalidAuctionStateException(Guid.NewGuid(), "Created", "start");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(400);
        
        var error = await ReadResponseAsync(context);
        error.Should().NotBeNull();
        error!.Status.Should().Be(400);
        error.Title.Should().Be("Bad Request");
    }

    #endregion

    #region Standard Exception Tests

    [Fact]
    public async Task InvokeAsync_WithArgumentException_Returns400()
    {
        // Arrange
        var exception = new ArgumentException("Invalid parameter value", "paramName");
        var middleware = _fixture.CreateExceptionMiddleware(exception, isDevelopment: true);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(400);
        
        var error = await ReadResponseAsync(context);
        error!.Status.Should().Be(400);
    }

    [Fact]
    public async Task InvokeAsync_WithInvalidOperationException_Returns400()
    {
        // Arrange
        var exception = new InvalidOperationException("Operation not valid");
        var middleware = _fixture.CreateExceptionMiddleware(exception, isDevelopment: true);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task InvokeAsync_WithUnauthorizedAccessException_Returns401()
    {
        // Arrange
        var exception = new UnauthorizedAccessException("Access denied");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        
        var error = await ReadResponseAsync(context);
        error!.Status.Should().Be(401);
        error.Title.Should().Be("Unauthorized");
    }

    [Fact]
    public async Task InvokeAsync_WithOperationCanceledException_Returns408()
    {
        // Arrange
        var exception = new OperationCanceledException("Request cancelled");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(408);
    }

    [Fact]
    public async Task InvokeAsync_WithUnhandledException_Returns500()
    {
        // Arrange
        var exception = new Exception("Something unexpected happened");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(500);
        
        var error = await ReadResponseAsync(context);
        error!.Status.Should().Be(500);
        error.Title.Should().Be("Internal Server Error");
    }

    #endregion

    #region Development vs Production Tests

    [Fact]
    public async Task InvokeAsync_InDevelopment_IncludesExceptionDetails()
    {
        // Arrange
        var exception = new Exception("Detailed error message with sensitive info");
        var middleware = _fixture.CreateExceptionMiddleware(exception, isDevelopment: true);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        var error = await ReadResponseAsync(context);
        error!.Detail.Should().Contain("Detailed error message");
    }

    [Fact]
    public async Task InvokeAsync_InProduction_HidesSensitiveDetails()
    {
        // Arrange
        var exception = new Exception("Database connection string: Server=prod;Password=secret123");
        var middleware = _fixture.CreateExceptionMiddleware(exception, isDevelopment: false);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        var error = await ReadResponseAsync(context);
        error!.Detail.Should().NotContain("Database");
        error.Detail.Should().NotContain("Password");
        error.Detail.Should().NotContain("secret123");
        error.Detail.Should().Contain("unexpected error"); // Generic message
    }

    #endregion

    #region TraceId Tests

    [Fact]
    public async Task InvokeAsync_IncludesTraceId()
    {
        // Arrange
        var exception = new Exception("Test error");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody(traceId: "test-trace-id-12345");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        var error = await ReadResponseAsync(context);
        error!.TraceId.Should().Be("test-trace-id-12345");
    }

    [Fact]
    public async Task InvokeAsync_IncludesInstancePath()
    {
        // Arrange
        var exception = new Exception("Test error");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody(path: "/api/auctions/123/start");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        var error = await ReadResponseAsync(context);
        error!.Instance.Should().Be("/api/auctions/123/start");
    }

    #endregion

    #region No Exception Tests

    [Fact]
    public async Task InvokeAsync_WithNoException_PassesThrough()
    {
        // Arrange
        var middleware = _fixture.CreateExceptionMiddleware(exceptionToThrow: null);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(200); // Default, unchanged
    }

    #endregion

    #region Content Type Tests

    [Fact]
    public async Task InvokeAsync_SetsCorrectContentType()
    {
        // Arrange
        var exception = new Exception("Test error");
        var middleware = _fixture.CreateExceptionMiddleware(exception);
        var context = _fixture.CreateHttpContextWithBody();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.ContentType.Should().Be("application/problem+json");
    }

    #endregion

    #region Helper Methods

    private async Task<ApiError?> ReadResponseAsync(Microsoft.AspNetCore.Http.DefaultHttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using StreamReader reader = new(context.Response.Body);
        string responseBody = await reader.ReadToEndAsync();
        return JsonSerializer.Deserialize<ApiError>(responseBody, _jsonOptions);
    }

    #endregion
}
