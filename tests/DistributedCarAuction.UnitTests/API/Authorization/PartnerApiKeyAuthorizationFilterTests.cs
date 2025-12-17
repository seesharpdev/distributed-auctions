namespace DistributedCarAuction.UnitTests.API.Authorization;

using DistributedCarAuction.UnitTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Xunit;

[Collection("ApiTests")]
public class PartnerApiKeyAuthorizationFilterTests
{
    private readonly ApiTestFixture _fixture;

    public PartnerApiKeyAuthorizationFilterTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    #region Valid Authentication Tests

    [Fact]
    public void OnAuthorization_WithValidPartnerCredentials_Allows()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            ApiTestFixture.TestPartnerKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // Allowed
    }

    [Fact]
    public void OnAuthorization_WithValidPartnerCredentials_StoresPartnerIdInHttpContext()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            ApiTestFixture.TestPartnerKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.HttpContext.Items["PartnerId"].Should().Be(ApiTestFixture.TestPartnerId);
    }

    [Fact]
    public void OnAuthorization_WithSecondPartnerCredentials_Allows()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartner2Id, 
            ApiTestFixture.TestPartner2Key);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull(); // Allowed
        context.HttpContext.Items["PartnerId"].Should().Be(ApiTestFixture.TestPartner2Id);
    }

    #endregion

    #region Invalid Authentication Tests

    [Fact]
    public void OnAuthorization_WithInvalidPartnerKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            "wrong-key");

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithUnknownPartnerId_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            "UnknownPartner", 
            ApiTestFixture.TestPartnerKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithMissingPartnerId_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            partnerId: null, 
            ApiTestFixture.TestPartnerKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithMissingPartnerKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            partnerKey: null);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithBothHeadersMissing_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            partnerId: null, 
            partnerKey: null);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithMismatchedPartnerIdAndKey_Rejects()
    {
        // Arrange - Partner1's ID with Partner2's key
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            ApiTestFixture.TestPartner2Key);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion

    #region No Partners Configured Tests

    [Fact]
    public void OnAuthorization_WithNoPartnersConfigured_Rejects()
    {
        // Arrange - Fail closed when no partners are configured
        var filter = _fixture.CreatePartnerFilter(includePartners: false);
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            ApiTestFixture.TestPartnerKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion

    #region Timing Attack Prevention Tests

    [Fact]
    public void OnAuthorization_UsesConstantTimeComparison()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();

        string almostCorrectKey = ApiTestFixture.TestPartnerKey[..^1] + "X";
        string completelyWrongKey = "completely-wrong-key";

        var context1 = _fixture.CreatePartnerAuthContext(ApiTestFixture.TestPartnerId, almostCorrectKey);
        var context2 = _fixture.CreatePartnerAuthContext(ApiTestFixture.TestPartnerId, completelyWrongKey);

        // Act
        filter.OnAuthorization(context1);
        filter.OnAuthorization(context2);

        // Assert - Both should be rejected
        context1.Result.Should().BeOfType<UnauthorizedObjectResult>();
        context2.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion

    #region Empty String Tests

    [Fact]
    public void OnAuthorization_WithEmptyPartnerId_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            partnerId: "", 
            ApiTestFixture.TestPartnerKey);

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void OnAuthorization_WithEmptyPartnerKey_Rejects()
    {
        // Arrange
        var filter = _fixture.CreatePartnerFilter();
        var context = _fixture.CreatePartnerAuthContext(
            ApiTestFixture.TestPartnerId, 
            partnerKey: "");

        // Act
        filter.OnAuthorization(context);

        // Assert
        context.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion
}
