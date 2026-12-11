namespace DistributedAuctions.UnitTests.Application.Services;

using AutoFixture;
using DistributedAuctions.Application.Common;
using DistributedAuctions.Application.DTOs;
using DistributedAuctions.Application.Services;
using DistributedAuctions.Domain.Entities;
using DistributedAuctions.Domain.Exceptions;
using DistributedAuctions.UnitTests.Fixtures;
using FluentAssertions;
using Moq;
using Xunit;

[Collection("ServiceTests")]
public class LotServiceTests
{
    private readonly ServiceTestFixture _fixture;
    private readonly LotService _sut;

    public LotServiceTests(ServiceTestFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMocks();
        
        _sut = new LotService(
            _fixture.UnitOfWorkFactoryMock.Object,
            _fixture.NotificationServiceMock.Object,
            _fixture.BroadcastServiceMock.Object,
            _fixture.SequenceGeneratorMock.Object,
            _fixture.AuctionLockManagerMock.Object,
            _fixture.LotLockManagerMock.Object);
    }

    #region CreateLotAsync Tests

    [Fact]
    public async Task CreateLotAsync_WithValidRequest_CreatesLot()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Guid vehicleId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        Auction auction = new("Test Auction", "Description");

        CreateLotRequest request = new(auctionId, vehicleId, 10000m, 15000m);

        _fixture.VehicleRepositoryMock
            .Setup(r => r.GetByIdAsync(vehicleId))
            .ReturnsAsync(vehicle);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        Result<Lot> result = await _sut.CreateLotAsync(request);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.AuctionId.Should().Be(auctionId);
        result.Value.Vehicle.Should().Be(vehicle);
        result.Value.StartingBid.Should().Be(10000m);
        result.Value.ReservePrice.Should().Be(15000m);

        _fixture.LotRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Lot>()), Times.Once);
        _fixture.AuctionRepositoryMock.Verify(r => r.UpdateAsync(auction), Times.Once);
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateLotAsync_WithNonExistentVehicle_ReturnsNotFoundFailure()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Guid vehicleId = Guid.NewGuid();
        CreateLotRequest request = new(auctionId, vehicleId, 10000m, null);

        _fixture.VehicleRepositoryMock
            .Setup(r => r.GetByIdAsync(vehicleId))
            .ReturnsAsync((Vehicle?)null);

        // Act
        Result<Lot> result = await _sut.CreateLotAsync(request);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("NOT_FOUND");
        result.Error.Message.Should().Contain("Vehicle");
    }

    [Fact]
    public async Task CreateLotAsync_WithNonExistentAuction_ReturnsNotFoundFailure()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Guid vehicleId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        CreateLotRequest request = new(auctionId, vehicleId, 10000m, null);

        _fixture.VehicleRepositoryMock
            .Setup(r => r.GetByIdAsync(vehicleId))
            .ReturnsAsync(vehicle);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync((Auction?)null);

        // Act
        Result<Lot> result = await _sut.CreateLotAsync(request);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("NOT_FOUND");
        result.Error.Message.Should().Contain("Auction");
    }

    [Fact]
    public async Task CreateLotAsync_OnConcurrencyException_Retries()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Guid vehicleId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        int callCount = 0;

        CreateLotRequest request = new(auctionId, vehicleId, 10000m, null);

        _fixture.VehicleRepositoryMock
            .Setup(r => r.GetByIdAsync(vehicleId))
            .ReturnsAsync(vehicle);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(() => new Auction("Test Auction", "Description"));

        _fixture.UnitOfWorkMock
            .Setup(u => u.CommitAsync())
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount < 2)
                    throw new ConcurrencyException("Auction", auctionId, 1, 2);
                return 1;
            });

        // Act
        Result<Lot> result = await _sut.CreateLotAsync(request);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Exactly(2));
    }

    #endregion

    #region PlaceBidAsync Tests

    [Fact]
    public async Task PlaceBidAsync_WithValidBid_ReturnsSuccessResult()
    {
        // Arrange
        Auction auction = _fixture.CreateActiveAuction();
        Lot lot = auction.Lots.First();
        Guid bidderId = Guid.NewGuid();
        
        BidRequest request = new(lot.Id, 15000m);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.Id))
            .ReturnsAsync(lot);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.AuctionId))
            .ReturnsAsync(auction);

        _fixture.SequenceGeneratorMock
            .Setup(s => s.GetNextSequenceAsync(lot.Id))
            .ReturnsAsync(1L);

        // Act
        BidResult result = await _sut.PlaceBidAsync(lot.Id, bidderId, 15000m);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.BidId.Should().NotBeNull();
        
        _fixture.SequenceGeneratorMock.Verify(s => s.GetNextSequenceAsync(lot.Id), Times.Once);
        _fixture.LotRepositoryMock.Verify(r => r.UpdateAsync(lot), Times.Once);
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Once);
        _fixture.NotificationServiceMock.Verify(n => n.NotifyBidPlaced(lot.Id, bidderId, 15000m), Times.Once);
    }

    [Fact]
    public async Task PlaceBidAsync_WithNonExistentLot_ReturnsFailureResult()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();
        Guid bidderId = Guid.NewGuid();
        BidRequest request = new(lotId, 15000m);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync((Lot?)null);

        // Act
        BidResult result = await _sut.PlaceBidAsync(lotId, bidderId, 15000m);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("not found");
    }

    [Fact]
    public async Task PlaceBidAsync_WithInactiveAuction_ReturnsFailureResult()
    {
        // Arrange
        Auction auction = new("Test", "Desc");
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        Lot lot = new(auction.Id, vehicle, 10000m, null);

        Guid bidderId = Guid.NewGuid();
        BidRequest request = new(lot.Id, 15000m);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.Id))
            .ReturnsAsync(lot);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.AuctionId))
            .ReturnsAsync(auction); // Auction is in Created state, not Active

        // Act
        BidResult result = await _sut.PlaceBidAsync(lot.Id, bidderId, 15000m);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("not active");
    }

    [Fact]
    public async Task PlaceBidAsync_WithLowBid_AcceptsBidWithValidityFeedback()
    {
        // Arrange - High availability: accept all bids, but provide validity feedback
        Auction auction = _fixture.CreateActiveAuction();
        Lot lot = auction.Lots.First();
        
        // Place a high bid first
        lot.PlaceBid(Guid.NewGuid(), 20000m, 1);
        
        Guid bidderId = Guid.NewGuid();
        BidRequest request = new(lot.Id, 15000m); // Lower than current highest

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.Id))
            .ReturnsAsync(lot);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.AuctionId))
            .ReturnsAsync(auction);

        _fixture.SequenceGeneratorMock
            .Setup(s => s.GetNextSequenceAsync(lot.Id))
            .ReturnsAsync(2L);

        // Act
        BidResult result = await _sut.PlaceBidAsync(lot.Id, bidderId, 15000m);

        // Assert
        result.Success.Should().BeTrue(); // Bid accepted (availability)
        result.IsCurrentlyHighest.Should().BeFalse(); // But not highest (feedback)
    }

    [Fact]
    public async Task PlaceBidAsync_AcquiresAndReleasesLock()
    {
        // Arrange
        Auction auction = _fixture.CreateActiveAuction();
        Lot lot = auction.Lots.First();
        SemaphoreSlim semaphore = new(1, 1);

        Guid bidderId = Guid.NewGuid();
        BidRequest request = new(lot.Id, 15000m);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.Id))
            .ReturnsAsync(lot);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.AuctionId))
            .ReturnsAsync(auction);

        _fixture.SequenceGeneratorMock
            .Setup(s => s.GetNextSequenceAsync(lot.Id))
            .ReturnsAsync(1L);

        _fixture.LotLockManagerMock
            .Setup(l => l.GetLock(lot.Id))
            .Returns(semaphore);

        // Act
        await _sut.PlaceBidAsync(lot.Id, bidderId, 15000m);

        // Assert - lock should be released
        semaphore.CurrentCount.Should().Be(1);
    }

    [Fact]
    public async Task PlaceBidAsync_OnConcurrencyException_Retries()
    {
        // Arrange
        int commitCallCount = 0;
        Auction auction = _fixture.CreateActiveAuction();
        Lot lot = auction.Lots.First();

        Guid bidderId = Guid.NewGuid();
        BidRequest request = new(lot.Id, 15000m);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.Id))
            .ReturnsAsync(lot);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.AuctionId))
            .ReturnsAsync(auction);

        _fixture.SequenceGeneratorMock
            .Setup(s => s.GetNextSequenceAsync(lot.Id))
            .ReturnsAsync(1L);

        _fixture.UnitOfWorkMock
            .Setup(u => u.CommitAsync())
            .ReturnsAsync(() =>
            {
                commitCallCount++;
                if (commitCallCount < 2)
                    throw new ConcurrencyException("Lot", lot.Id, 1, 2);
                return 1;
            });

        // Act
        BidResult result = await _sut.PlaceBidAsync(lot.Id, bidderId, 15000m);

        // Assert
        result.Success.Should().BeTrue();
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task PlaceBidAsync_WithInvalidAmount_ReturnsFailureResult()
    {
        // Arrange
        Auction auction = _fixture.CreateActiveAuction();
        Lot lot = auction.Lots.First();

        Guid bidderId = Guid.NewGuid();
        BidRequest request = new(lot.Id, -100m);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.Id))
            .ReturnsAsync(lot);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(lot.AuctionId))
            .ReturnsAsync(auction);

        // Act
        BidResult result = await _sut.PlaceBidAsync(lot.Id, bidderId, -100m);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("amount");
    }

    #endregion

    #region GetHighestBidAsync Tests

    [Fact]
    public async Task GetHighestBidAsync_WithExistingLot_ReturnsHighestBid()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        Lot lot = new(Guid.NewGuid(), vehicle, 10000m, null);
        lot.PlaceBid(Guid.NewGuid(), 15000m, 1);
        lot.PlaceBid(Guid.NewGuid(), 20000m, 2);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync(lot);

        // Act
        Result<decimal> result = await _sut.GetHighestBidAsync(lotId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(20000m);
    }

    [Fact]
    public async Task GetHighestBidAsync_WithNonExistentLot_ReturnsNotFoundFailure()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync((Lot?)null);

        // Act
        Result<decimal> result = await _sut.GetHighestBidAsync(lotId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("NOT_FOUND");
    }

    #endregion

    #region GetWinnerAsync Tests

    [Fact]
    public async Task GetWinnerAsync_WithWinningBid_ReturnsWinnerId()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();
        Guid winnerId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        Lot lot = new(Guid.NewGuid(), vehicle, 10000m, 15000m); // Reserve: 15000
        lot.PlaceBid(Guid.NewGuid(), 12000m, 1);
        lot.PlaceBid(winnerId, 20000m, 2); // Above reserve

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync(lot);

        // Act
        Result<Guid?> result = await _sut.GetWinnerAsync(lotId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(winnerId);
    }

    [Fact]
    public async Task GetWinnerAsync_WithBidsBelowReserve_ReturnsNullWinner()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        Lot lot = new(Guid.NewGuid(), vehicle, 10000m, 25000m); // Reserve: 25000
        lot.PlaceBid(Guid.NewGuid(), 12000m, 1);
        lot.PlaceBid(Guid.NewGuid(), 20000m, 2); // Below reserve

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync(lot);

        // Act
        Result<Guid?> result = await _sut.GetWinnerAsync(lotId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetWinnerAsync_WithNonExistentLot_ReturnsNotFoundFailure()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync((Lot?)null);

        // Act
        Result<Guid?> result = await _sut.GetWinnerAsync(lotId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("NOT_FOUND");
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_WithExistingLot_ReturnsLot()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();
        Vehicle vehicle = _fixture.Fixture.Create<Vehicle>();
        Lot lot = new(Guid.NewGuid(), vehicle, 10000m, null);

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync(lot);

        // Act
        Result<Lot> result = await _sut.GetByIdAsync(lotId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(lot);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentLot_ReturnsNotFoundFailure()
    {
        // Arrange
        Guid lotId = Guid.NewGuid();

        _fixture.LotRepositoryMock
            .Setup(r => r.GetByIdAsync(lotId))
            .ReturnsAsync((Lot?)null);

        // Act
        Result<Lot> result = await _sut.GetByIdAsync(lotId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("NOT_FOUND");
    }

    #endregion
}
