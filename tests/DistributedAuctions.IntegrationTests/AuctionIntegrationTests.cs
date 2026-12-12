namespace DistributedAuctions.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DistributedAuctions.API.DTOs;
using DistributedAuctions.Application.DTOs;
using DistributedAuctions.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

/// <summary>
/// Comprehensive integration tests covering:
/// - Complete auction structure creation
/// - Auction state transitions
/// - Bid placement and ordering
/// - Partner notifications
/// - Winner verification and bid integrity
/// </summary>
public class AuctionIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    // Test API key - must be configured in the test factory
    private const string TestApiKey = "test-integration-api-key-12345";
    private const string TestPartnerId = "ExternalAuctionPartner1";
    private const string TestPartnerKey = "test-partner-key-12345";

    public AuctionIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                        [$"Partners:{TestPartnerId}:Description"] = "External Auction Platform Partner 1",
                        [$"Partners:ExternalAuctionPartner2:ApiKey"] = "partner2-test-key-67890",
                        [$"Partners:ExternalAuctionPartner2:Description"] = "External Auction Platform Partner 2",
                    }!);
                });
            })
            .CreateClient();

        _client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    #region Helper Methods

    private async Task<Guid> CreateVehicleAsync(CreateVehicleRequest request)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(ApiEndpoints.Vehicles.Base, request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        JsonElement json = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);

        return json.GetProperty("Id").GetGuid();
    }

    private async Task<Guid> CreateAuctionAsync(string title, string description)
    {
        CreateAuctionRequest request = new(title, description);
        HttpResponseMessage response = await _client.PostAsJsonAsync(ApiEndpoints.Auctions.Base, request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        JsonElement json = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);

        return json.GetProperty("Id").GetGuid();
    }

    private async Task<Guid> CreateLotAsync(Guid auctionId, Guid vehicleId, decimal startingBid, decimal? reservePrice = null)
    {
        CreateLotRequest request = new(auctionId, vehicleId, startingBid, reservePrice);
        HttpResponseMessage response = await _client.PostAsJsonAsync(ApiEndpoints.Lots.Base, request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        JsonElement json = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);

        return json.GetProperty("Id").GetGuid();
    }

    private async Task<BidResult> PlaceBidAsync(Guid lotId, Guid bidderId, decimal amount)
    {
        BidRequest request = new(lotId, amount);
        using HttpRequestMessage httpRequest = new(HttpMethod.Post, ApiEndpoints.Lots.Bids);
        httpRequest.Headers.Add("X-Bidder-Id", bidderId.ToString());
        httpRequest.Content = JsonContent.Create(request);

        HttpResponseMessage response = await _client.SendAsync(httpRequest);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        BidResult? result = await response.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        result.Should().NotBeNull();

        return result!;
    }

    private async Task StartAuctionAsync(Guid auctionId)
    {
        HttpResponseMessage response = await _client.PostAsync(ApiEndpoints.Auctions.Start(auctionId), null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task CloseAuctionAsync(Guid auctionId)
    {
        HttpResponseMessage response = await _client.PostAsync(ApiEndpoints.Auctions.Close(auctionId), null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<decimal> GetHighestBidAsync(Guid lotId)
    {
        HttpResponseMessage response = await _client.GetAsync(ApiEndpoints.Lots.HighestBid(lotId));
        JsonElement json = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);

        return json.GetProperty("highestBid").GetDecimal();
    }

    private async Task<Guid?> GetWinnerAsync(Guid lotId)
    {
        HttpResponseMessage response = await _client.GetAsync(ApiEndpoints.Lots.Winner(lotId));
        JsonElement json = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        JsonElement winnerProperty = json.GetProperty("winner");

        return winnerProperty.ValueKind == JsonValueKind.Null ? null : winnerProperty.GetGuid();
    }

    private async Task<int> GetAuctionStateAsync(Guid auctionId)
    {
        HttpResponseMessage response = await _client.GetAsync(ApiEndpoints.Auctions.ById(auctionId));
        JsonElement json = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        
        return json.GetProperty("State").GetInt32();
    }

    private async Task<BidResult> PlacePartnerBidAsync(string partnerId, Guid lotId, Guid bidderId, decimal amount)
    {
        PartnerBidRequest partnerBid = new(partnerId, lotId, bidderId, amount);

        using HttpRequestMessage request = new(HttpMethod.Post, ApiEndpoints.Partners.Bids);
        request.Headers.Add("X-Partner-Id", partnerId);
        request.Headers.Add("X-Partner-Key", TestPartnerKey);
        request.Content = JsonContent.Create(partnerBid);

        HttpResponseMessage response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        BidResult? result = await response.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        result.Should().NotBeNull();

        return result!;
    }

    #endregion

    #region Test Data Factories

    private static CreateVehicleRequest CreateBmwI4Request() => new(
        VehicleType.Sedan,
        "BMW",
        "i4 M50",
        2023,
        "WBY73AW09PCN12345",
        28000m,
        "Brooklyn Grey",
        new Dictionary<string, object>
        {
            { "NumberOfDoors", 4 },
            { "HasSunroof", true }
        });

    private static CreateVehicleRequest CreateFordRangerRaptorRequest() => new(
        VehicleType.Truck,
        "Ford",
        "Ranger Raptor",
        2023,
        "6FPPX8EE7NPC12345",
        22000m,
        "Conquer Grey",
        new Dictionary<string, object>
        {
            { "LoadCapacityKg", 620 },
            { "BedLengthCm", 154 },
            { "HasFourWheelDrive", true }
        });

    private static CreateVehicleRequest CreateMiniCountrymanRequest() => new(
        VehicleType.SUV,
        "MINI",
        "Countryman Cooper S John Cooper Works",
        2022,
        "WMWXU9C50N2P12345",
        35000m,
        "Chili Red",
        new Dictionary<string, object>
        {
            { "SeatingCapacity", 5 },
            { "HasFourWheelDrive", true },
            { "CargoCapacityLiters", 450 }
        });

    private static CreateVehicleRequest CreateBmw330eRequest() => new(
        VehicleType.Sedan,
        "BMW",
        "330e",
        2023,
        "WBA53FJ09PCK12345",
        18000m,
        "Alpine White",
        new Dictionary<string, object>
        {
            { "NumberOfDoors", 4 },
            { "HasSunroof", true }
        });

    #endregion

    [Fact]
    public async Task CompleteAuctionWorkflow_ShouldSucceed()
    {
        // Arrange: Create Vehicles
        Guid bmwId = await CreateVehicleAsync(CreateBmwI4Request());
        Guid raptorId = await CreateVehicleAsync(CreateFordRangerRaptorRequest());
        Guid miniId = await CreateVehicleAsync(CreateMiniCountrymanRequest());

        // Create Auction
        Guid auctionId = await CreateAuctionAsync(
            "December Car Auction 2025",
            "Premium vehicles auction featuring sedans, trucks, and SUVs");
        
        (await GetAuctionStateAsync(auctionId)).Should().Be((int)AuctionState.Created);

        // Create Lots
        Guid lot1Id = await CreateLotAsync(auctionId, bmwId, 15000m, 18000m);
        Guid lot2Id = await CreateLotAsync(auctionId, raptorId, 20000m, 25000m);
        Guid lot3Id = await CreateLotAsync(auctionId, miniId, 25000m);

        // Start Auction
        await StartAuctionAsync(auctionId);
        (await GetAuctionStateAsync(auctionId)).Should().Be((int)AuctionState.Active);

        // Place Bids
        Guid bidder1 = Guid.NewGuid();
        Guid bidder2 = Guid.NewGuid();
        Guid bidder3 = Guid.NewGuid();

        // Lot 1 - BMW i4 M50 (multiple bids, testing ordering)
        BidResult bid1Result = await PlaceBidAsync(lot1Id, bidder1, 16000m);
        bid1Result.Success.Should().BeTrue();
        bid1Result.CurrentHighestBid.Should().Be(16000m);

        BidResult bid2Result = await PlaceBidAsync(lot1Id, bidder2, 17000m);
        bid2Result.Success.Should().BeTrue();
        bid2Result.CurrentHighestBid.Should().Be(17000m);

        BidResult bid3Result = await PlaceBidAsync(lot1Id, bidder3, 19000m);
        bid3Result.Success.Should().BeTrue();
        bid3Result.CurrentHighestBid.Should().Be(19000m);

        // Test low bid - HIGH AVAILABILITY: accepted but not currently highest
        BidRequest lowBid = new(lot1Id, 18000m);
        using HttpRequestMessage lowBidRequest = new(HttpMethod.Post, ApiEndpoints.Lots.Bids);
        lowBidRequest.Headers.Add("X-Bidder-Id", bidder1.ToString());
        lowBidRequest.Content = JsonContent.Create(lowBid);
        HttpResponseMessage lowBidResponse = await _client.SendAsync(lowBidRequest);
        lowBidResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        BidResult? lowBidResult = await lowBidResponse.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        lowBidResult.Should().NotBeNull();
        lowBidResult!.Success.Should().BeTrue();  // Bid accepted (availability)
        lowBidResult.IsCurrentlyHighest.Should().BeFalse();  // But not the highest (consistency feedback)

        // Lot 2 - Ford Ranger Raptor (single bid below reserve)
        await PlaceBidAsync(lot2Id, bidder1, 23000m);

        // Lot 3 - MINI Countryman JCW (bid above starting, no reserve)
        await PlaceBidAsync(lot3Id, bidder2, 27000m);

        // Partner Bids (with proper authentication)
        Guid partnerBidderId = Guid.NewGuid();
        BidResult partnerBidResult = await PlacePartnerBidAsync(TestPartnerId, lot2Id, partnerBidderId, 26000m);
        partnerBidResult.Success.Should().BeTrue();

        // Verify Highest Bids
        (await GetHighestBidAsync(lot1Id)).Should().Be(19000m);
        (await GetHighestBidAsync(lot2Id)).Should().Be(26000m);

        // Close Auction
        await CloseAuctionAsync(auctionId);
        (await GetAuctionStateAsync(auctionId)).Should().Be((int)AuctionState.Ended);

        // Verify Winners
        (await GetWinnerAsync(lot1Id)).Should().Be(bidder3);
        (await GetWinnerAsync(lot2Id)).Should().Be(partnerBidderId);
        (await GetWinnerAsync(lot3Id)).Should().Be(bidder2);

        // Verify bids are rejected when the auction is closed
        BidRequest postCloseBid = new(lot1Id, 20000m);
        using HttpRequestMessage postCloseRequest = new(HttpMethod.Post, ApiEndpoints.Lots.Bids);
        postCloseRequest.Headers.Add("X-Bidder-Id", bidder1.ToString());
        postCloseRequest.Content = JsonContent.Create(postCloseBid);
        HttpResponseMessage postCloseBidResponse = await _client.SendAsync(postCloseRequest);
        postCloseBidResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task VehicleSearch_ShouldReturnFilteredResults()
    {
        // Create multiple vehicles
        await CreateVehicleAsync(CreateBmwI4Request());
        await CreateVehicleAsync(CreateBmw330eRequest());
        await CreateVehicleAsync(CreateMiniCountrymanRequest());

        // Search by make
        SearchFilter searchFilter = new(Make: "BMW");
        HttpResponseMessage searchResponse = await _client.PostAsJsonAsync(ApiEndpoints.Vehicles.Search, searchFilter);
        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonElement resultsJson = await searchResponse.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        resultsJson.GetArrayLength().Should().BeGreaterThanOrEqualTo(2);
        
        foreach (JsonElement vehicle in resultsJson.EnumerateArray())
        {
            vehicle.GetProperty("Make").GetString().Should().Contain("BMW");
        }

        // Search by type
        SearchFilter typeFilter = new(VehicleType: VehicleType.Sedan);
        HttpResponseMessage typeResponse = await _client.PostAsJsonAsync(ApiEndpoints.Vehicles.Search, typeFilter);
        typeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonElement typeResultsJson = await typeResponse.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
        
        foreach (JsonElement vehicle in typeResultsJson.EnumerateArray())
        {
            vehicle.GetProperty("VehicleType").GetInt32().Should().Be((int)VehicleType.Sedan);
        }
    }

    [Fact]
    public async Task AuctionStateValidation_ShouldEnforceRules()
    {
        // Create auction
        Guid auctionId = await CreateAuctionAsync("Test Auction", "Testing state transitions");

        // Cannot close auction before starting (wrong state transition)
        HttpResponseMessage closeBeforeStartResponse = await _client.PostAsync(ApiEndpoints.Auctions.Close(auctionId), null);
        closeBeforeStartResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Cannot start auction without lots
        HttpResponseMessage startWithoutLotsResponse = await _client.PostAsync(ApiEndpoints.Auctions.Start(auctionId), null);
        startWithoutLotsResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BidValidation_HighAvailability_ShouldAcceptAllBidsWithValidityFeedback()
    {
        // Setup: Create vehicle, auction, lot
        Guid vehicleId = await CreateVehicleAsync(CreateBmw330eRequest());
        Guid auctionId = await CreateAuctionAsync("Bid Test Auction", "Testing high-availability bidding");
        Guid lotId = await CreateLotAsync(auctionId, vehicleId, 5000m);

        // Start auction
        await StartAuctionAsync(auctionId);

        Guid bidderId1 = Guid.NewGuid();
        Guid bidderId2 = Guid.NewGuid();

        // First bid - valid and highest
        BidResult firstBid = await PlaceBidAsync(lotId, bidderId1, 6000m);
        firstBid.Success.Should().BeTrue();
        firstBid.IsCurrentlyHighest.Should().BeTrue();

        // Second bid - equal amount (accepted but not highest)
        BidRequest equalBid = new(lotId, 6000m);
        using HttpRequestMessage equalRequest = new(HttpMethod.Post, ApiEndpoints.Lots.Bids);
        equalRequest.Headers.Add("X-Bidder-Id", bidderId2.ToString());
        equalRequest.Content = JsonContent.Create(equalBid);
        HttpResponseMessage equalResponse = await _client.SendAsync(equalRequest);
        equalResponse.StatusCode.Should().Be(HttpStatusCode.OK);  // Accepted for availability
        BidResult? equalResult = await equalResponse.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        equalResult.Should().NotBeNull();
        equalResult!.Success.Should().BeTrue();  // Bid was accepted
        equalResult.IsCurrentlyHighest.Should().BeFalse();  // But not the highest

        // Third bid - lower amount (accepted but not highest)
        BidRequest lowBid = new(lotId, 5500m);
        using HttpRequestMessage lowRequest = new(HttpMethod.Post, ApiEndpoints.Lots.Bids);
        lowRequest.Headers.Add("X-Bidder-Id", Guid.NewGuid().ToString());
        lowRequest.Content = JsonContent.Create(lowBid);
        HttpResponseMessage lowResponse = await _client.SendAsync(lowRequest);
        lowResponse.StatusCode.Should().Be(HttpStatusCode.OK);  // Accepted for availability
        BidResult? lowResult = await lowResponse.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        lowResult.Should().NotBeNull();
        lowResult!.Success.Should().BeTrue();  // Bid was accepted
        lowResult.IsCurrentlyHighest.Should().BeFalse();  // But not the highest

        // Verify highest bid is still the first valid one
        decimal highestBid = await GetHighestBidAsync(lotId);
        highestBid.Should().Be(6000m);

        // Fourth bid - higher amount (accepted and is highest)
        BidResult higherBid = await PlaceBidAsync(lotId, bidderId2, 7000m);
        higherBid.Success.Should().BeTrue();
        higherBid.IsCurrentlyHighest.Should().BeTrue();
        higherBid.CurrentHighestBid.Should().Be(7000m);
    }

    #region API Key Authentication Tests

    [Fact]
    public async Task MissingApiKey_ShouldReturn401()
    {
        // Arrange: Create client without API key
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                    }!);
                });
            });

        using var client = factory.CreateClient();
        // Intentionally NOT adding X-Api-Key header

        // Act - use search endpoint which is POST
        var searchFilter = new SearchFilter();
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Vehicles.Search, searchFilter);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task InvalidApiKey_ShouldReturn401()
    {
        // Arrange: Create client with invalid API key
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "invalid-key-12345");

        // Act - use search endpoint which is POST
        var searchFilter = new SearchFilter();
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Vehicles.Search, searchFilter);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ValidApiKey_ShouldAllowAccess()
    {
        // Arrange: Use the fixture's pre-configured client with valid key
        // Act - use search endpoint which is POST
        var searchFilter = new SearchFilter();
        HttpResponseMessage response = await _client.PostAsJsonAsync(ApiEndpoints.Vehicles.Search, searchFilter);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region Partner Authentication Security Tests

    [Fact]
    public async Task MissingPartnerIdHeader_ShouldReturn401()
    {
        // Arrange: Client with API key but no partner headers
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        // Intentionally NOT adding X-Partner-Id or X-Partner-Key headers

        // Act
        var partnerBid = new PartnerBidRequest(TestPartnerId, Guid.NewGuid(), Guid.NewGuid(), 1000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MissingPartnerKeyHeader_ShouldReturn401()
    {
        // Arrange: Client with API key and Partner-Id but no Partner-Key
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        client.DefaultRequestHeaders.Add("X-Partner-Id", TestPartnerId);
        // Intentionally NOT adding X-Partner-Key header

        // Act
        var partnerBid = new PartnerBidRequest(TestPartnerId, Guid.NewGuid(), Guid.NewGuid(), 1000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task InvalidPartnerKey_ShouldReturn401()
    {
        // Arrange: Client with valid Partner-Id but wrong Partner-Key
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        client.DefaultRequestHeaders.Add("X-Partner-Id", TestPartnerId);
        client.DefaultRequestHeaders.Add("X-Partner-Key", "wrong-key-12345");

        // Act
        var partnerBid = new PartnerBidRequest(TestPartnerId, Guid.NewGuid(), Guid.NewGuid(), 1000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnknownPartnerId_ShouldReturn401()
    {
        // Arrange: Client with unknown Partner-Id
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        client.DefaultRequestHeaders.Add("X-Partner-Id", "UnknownPartner");
        client.DefaultRequestHeaders.Add("X-Partner-Key", TestPartnerKey);

        // Act
        var partnerBid = new PartnerBidRequest("UnknownPartner", Guid.NewGuid(), Guid.NewGuid(), 1000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PartnerIdMismatch_ShouldReturn400()
    {
        // Arrange: Client authenticated as TestPartnerId but request body has different PartnerId
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                        [$"Partners:ExternalAuctionPartner2:ApiKey"] = "partner2-test-key-67890",
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        client.DefaultRequestHeaders.Add("X-Partner-Id", TestPartnerId);
        client.DefaultRequestHeaders.Add("X-Partner-Key", TestPartnerKey);

        // Act - Request body has Partner2's ID but authenticated as Partner1
        var partnerBid = new PartnerBidRequest("ExternalAuctionPartner2", Guid.NewGuid(), Guid.NewGuid(), 1000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert - Should be 400 Bad Request (PARTNER_ID_MISMATCH), not 401
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await response.Content.ReadFromJsonAsync<ApiError>(_jsonOptions);
        error!.ErrorCode.Should().Be("PARTNER_ID_MISMATCH");
    }

    [Fact]
    public async Task NoPartnersConfigured_ShouldFailClosed_Return401()
    {
        // Arrange: Client with API key.
        // We need to ensure the "Partners" section has NO children to trigger the fail-closed logic.
        // WebApplicationFactory merges configuration. Since appsettings.json has partners,
        // we must specifically nullify or clear them.
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    // Remove all existing configuration sources to start with a clean slate
                    config.Sources.Clear();

                    // Add only the minimum required configuration
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        // DO NOT add any "Partners" keys here
                    }!);
                });
            });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);
        client.DefaultRequestHeaders.Add("X-Partner-Id", TestPartnerId);
        client.DefaultRequestHeaders.Add("X-Partner-Key", TestPartnerKey);

        // Act
        var partnerBid = new PartnerBidRequest(TestPartnerId, Guid.NewGuid(), Guid.NewGuid(), 1000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert - Fail closed: reject all partner requests when not configured
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Partner API is not configured");
    }

    [Fact]
    public async Task ValidPartnerAuth_ShouldAllowAccess()
    {
        // Arrange: Use the fixture's pre-configured client with valid partner credentials
        // Already configured in constructor with TestPartnerId and TestPartnerKey
        // Set up a lot first
        var vehicleId = await CreateVehicleAsync(CreateBmw330eRequest());
        var auctionId = await CreateAuctionAsync("Partner Auth Test", "Testing partner auth");
        var lotId = await CreateLotAsync(auctionId, vehicleId, 5000m);
        await StartAuctionAsync(auctionId);

        // Act
        var partnerBid = new PartnerBidRequest(TestPartnerId, lotId, Guid.NewGuid(), 6000m);
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiEndpoints.Partners.Bids);
        request.Headers.Add("X-Partner-Id", TestPartnerId);
        request.Headers.Add("X-Partner-Key", TestPartnerKey);
        request.Content = JsonContent.Create(partnerBid);

        HttpResponseMessage response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        result!.Success.Should().BeTrue();
    }

    [Fact]
    public async Task PartnerAuth_DoesNotRequireApiKey_OnlyPartnerHeaders()
    {
        // Arrange: Create a dedicated factory for this test
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ApiKey"] = TestApiKey,
                        [$"Partners:{TestPartnerId}:ApiKey"] = TestPartnerKey,
                    }!);
                });
            });

        // Create a client with API key for setup
        using var setupClient = factory.CreateClient();
        setupClient.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey);

        // Helper to create vehicle using setup client
        async Task<Guid> CreateVehicleAsyncLocal(CreateVehicleRequest request)
        {
            HttpResponseMessage resp = await setupClient.PostAsJsonAsync(ApiEndpoints.Vehicles.Base, request);
            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            JsonElement json = await resp.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
            return json.GetProperty("Id").GetGuid();
        }

        async Task<Guid> CreateAuctionAsyncLocal(string title, string description)
        {
            CreateAuctionRequest req = new(title, description);
            HttpResponseMessage resp = await setupClient.PostAsJsonAsync(ApiEndpoints.Auctions.Base, req);
            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            JsonElement json = await resp.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
            return json.GetProperty("Id").GetGuid();
        }

        async Task<Guid> CreateLotAsyncLocal(Guid auctionId, Guid vehicleId, decimal startingBid, decimal? reservePrice = null)
        {
            CreateLotRequest req = new(auctionId, vehicleId, startingBid, reservePrice);
            HttpResponseMessage resp = await setupClient.PostAsJsonAsync(ApiEndpoints.Lots.Base, req);
            resp.StatusCode.Should().Be(HttpStatusCode.Created);
            JsonElement json = await resp.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
            return json.GetProperty("Id").GetGuid();
        }

        async Task StartAuctionAsyncLocal(Guid auctionId)
        {
            HttpResponseMessage resp = await setupClient.PostAsync(ApiEndpoints.Auctions.Start(auctionId), null);
            resp.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // Create test data using the setup client (which has X-Api-Key)
        var vehicleId = await CreateVehicleAsyncLocal(CreateBmw330eRequest());
        var auctionId = await CreateAuctionAsyncLocal("Partner Auth Test 2", "Testing partner auth without API key");
        var lotId = await CreateLotAsyncLocal(auctionId, vehicleId, 5000m);
        await StartAuctionAsyncLocal(auctionId);

        // Now create a separate client with ONLY partner headers (no X-Api-Key)
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Partner-Id", TestPartnerId);
        client.DefaultRequestHeaders.Add("X-Partner-Key", TestPartnerKey);
        // NO X-Api-Key header - PartnerController only uses [PartnerApiKeyRequired]

        // Act - Should succeed with just partner auth (no X-Api-Key needed)
        var partnerBid = new PartnerBidRequest(TestPartnerId, lotId, Guid.NewGuid(), 6000m);
        HttpResponseMessage response = await client.PostAsJsonAsync(ApiEndpoints.Partners.Bids, partnerBid);

        // Assert - Should succeed because PartnerController has [PartnerApiKeyRequired] not [ApiKeyRequired]
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<BidResult>(_jsonOptions);
        result!.Success.Should().BeTrue();
    }

    #endregion
}
