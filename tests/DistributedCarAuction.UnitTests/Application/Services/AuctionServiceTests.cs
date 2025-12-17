namespace DistributedCarAuction.UnitTests.Application.Services;

using DistributedCarAuction.Application.DTOs;
using DistributedCarAuction.Application.Services;
using DistributedCarAuction.Domain.Entities;
using DistributedCarAuction.Domain.Enums;
using DistributedCarAuction.Domain.Exceptions;
using DistributedCarAuction.UnitTests.Fixtures;
using FluentAssertions;
using Moq;
using Xunit;

[Collection("ServiceTests")]
public class AuctionServiceTests
{
    private readonly ServiceTestFixture _fixture;
    private readonly AuctionService _sut;

    public AuctionServiceTests(ServiceTestFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMocks();
        
        _sut = new AuctionService(
            _fixture.UnitOfWorkFactoryMock.Object,
            _fixture.NotificationServiceMock.Object,
            _fixture.BroadcastServiceMock.Object,
            _fixture.AuctionLockManagerMock.Object);
    }

    #region CreateAuctionAsync Tests

    [Fact]
    public async Task CreateAuctionAsync_WithValidRequest_CreatesAuction()
    {
        // Arrange
        CreateAuctionRequest request = new("Test Auction", "Test Description");

        _fixture.AuctionRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Auction>()))
            .ReturnsAsync((Auction a) => a);

        // Act
        Auction result = await _sut.CreateAuctionAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Test Auction");
        result.Description.Should().Be("Test Description");
        result.State.Should().Be(AuctionState.Created);

        _fixture.AuctionRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Auction>()), Times.Once);
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Once);
        _fixture.BroadcastServiceMock.Verify(b => b.BroadcastAuctionAsync(It.IsAny<Auction>()), Times.Once);
    }

    [Fact]
    public async Task CreateAuctionAsync_WithNullTitle_ThrowsArgumentException()
    {
        // Arrange
        CreateAuctionRequest request = new(null!, "Description");

        // Act
        Func<Task> act = async () => await _sut.CreateAuctionAsync(request);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    #endregion

    #region StartAuctionAsync Tests

    [Fact]
    public async Task StartAuctionAsync_WithValidAuction_StartsAuction()
    {
        // Arrange
        Auction auction = _fixture.CreateAuctionWithLot();
        Guid auctionId = auction.Id;

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        await _sut.StartAuctionAsync(auctionId);

        // Assert
        auction.State.Should().Be(AuctionState.Active);
        _fixture.AuctionRepositoryMock.Verify(r => r.UpdateAsync(auction), Times.Once);
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Once);
        _fixture.NotificationServiceMock.Verify(n => n.NotifyAuctionStateChanged(auctionId, AuctionState.Active), Times.Once);
    }

    [Fact]
    public async Task StartAuctionAsync_WithNonExistentAuction_ThrowsInvalidOperationException()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync((Auction?)null);

        // Act
        Func<Task> act = async () => await _sut.StartAuctionAsync(auctionId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{auctionId}*not found*");
    }

    [Fact]
    public async Task StartAuctionAsync_WithAuctionWithoutLots_ThrowsInvalidOperationException()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Auction auction = new("Test Auction", "Description");

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        Func<Task> act = async () => await _sut.StartAuctionAsync(auctionId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*without lots*");
    }

    [Fact]
    public async Task StartAuctionAsync_AcquiresAndReleasesLock()
    {
        // Arrange
        Auction auction = _fixture.CreateAuctionWithLot();
        Guid auctionId = auction.Id;
        SemaphoreSlim semaphore = new(1, 1);

        _fixture.AuctionLockManagerMock
            .Setup(l => l.GetLock(auctionId))
            .Returns(semaphore);

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        await _sut.StartAuctionAsync(auctionId);

        // Assert - lock should be released (count back to 1)
        semaphore.CurrentCount.Should().Be(1);
        _fixture.AuctionLockManagerMock.Verify(l => l.GetLock(auctionId), Times.Once);
    }

    [Fact]
    public async Task StartAuctionAsync_OnConcurrencyException_Retries()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        int callCount = 0;

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(() => _fixture.CreateAuctionWithLot());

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
        await _sut.StartAuctionAsync(auctionId);

        // Assert - should have been called twice (first failed, second succeeded)
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Exactly(2));
    }

    #endregion

    #region CloseAuctionAsync Tests

    [Fact]
    public async Task CloseAuctionAsync_WithActiveAuction_ClosesAuction()
    {
        // Arrange
        Auction auction = _fixture.CreateActiveAuction();
        Guid auctionId = auction.Id;

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        await _sut.CloseAuctionAsync(auctionId);

        // Assert
        auction.State.Should().Be(AuctionState.Ended);
        _fixture.AuctionRepositoryMock.Verify(r => r.UpdateAsync(auction), Times.Once);
        _fixture.UnitOfWorkMock.Verify(u => u.CommitAsync(), Times.Once);
        _fixture.NotificationServiceMock.Verify(n => n.NotifyAuctionStateChanged(auctionId, AuctionState.Ended), Times.Once);
        _fixture.AuctionLockManagerMock.Verify(l => l.ReleaseLock(auctionId), Times.Once);
    }

    [Fact]
    public async Task CloseAuctionAsync_WithNonExistentAuction_ThrowsInvalidOperationException()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync((Auction?)null);

        // Act
        Func<Task> act = async () => await _sut.CloseAuctionAsync(auctionId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{auctionId}*not found*");
    }

    [Fact]
    public async Task CloseAuctionAsync_WithCreatedAuction_ThrowsInvalidOperationException()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Auction auction = new("Test Auction", "Description");

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        Func<Task> act = async () => await _sut.CloseAuctionAsync(auctionId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Created state*");
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_WithExistingAuction_ReturnsAuction()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();
        Auction auction = new("Test Auction", "Description");

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync(auction);

        // Act
        Auction? result = await _sut.GetByIdAsync(auctionId);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Test Auction");
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingAuction_ReturnsNull()
    {
        // Arrange
        Guid auctionId = Guid.NewGuid();

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetByIdAsync(auctionId))
            .ReturnsAsync((Auction?)null);

        // Act
        Auction? result = await _sut.GetByIdAsync(auctionId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_ReturnsAllAuctions()
    {
        // Arrange
        List<Auction> auctions = new()
        {
            new("Auction 1", "Description 1"),
            new("Auction 2", "Description 2")
        };

        _fixture.AuctionRepositoryMock
            .Setup(r => r.GetAllAsync())
            .ReturnsAsync(auctions);

        // Act
        List<Auction> result = await _sut.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
    }

    #endregion
}
