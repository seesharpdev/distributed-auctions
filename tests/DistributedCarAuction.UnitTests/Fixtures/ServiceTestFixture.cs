namespace DistributedCarAuction.UnitTests.Fixtures;

using AutoFixture;
using AutoFixture.AutoMoq;
using DistributedCarAuction.Application.Interfaces;
using DistributedCarAuction.Application.Interfaces.Repositories;
using DistributedCarAuction.Application.Services;
using DistributedCarAuction.Domain.Entities;
using Moq;
using Xunit;

/// <summary>
/// Shared fixture for application service tests.
/// Provides pre-configured AutoFixture with AutoMoq and common mock setups.
/// </summary>
public class ServiceTestFixture : IDisposable
{
    public IFixture Fixture { get; }
    
    // Common mocks shared across tests
    public Mock<IUnitOfWorkFactory> UnitOfWorkFactoryMock { get; }
    public Mock<IUnitOfWork> UnitOfWorkMock { get; }
    public Mock<IAuctionRepository> AuctionRepositoryMock { get; }
    public Mock<ILotRepository> LotRepositoryMock { get; }
    public Mock<IVehicleRepository> VehicleRepositoryMock { get; }
    public Mock<INotificationService> NotificationServiceMock { get; }
    public Mock<IBroadcastService> BroadcastServiceMock { get; }
    public Mock<ISequenceGenerator> SequenceGeneratorMock { get; }
    public Mock<IAuctionLockManager> AuctionLockManagerMock { get; }
    public Mock<ILotLockManager> LotLockManagerMock { get; }

    public ServiceTestFixture()
    {
        Fixture = new Fixture().Customize(new AutoMoqCustomization { ConfigureMembers = true });
        
        // Customize fixture to generate valid domain objects
        Fixture.Customize<Vehicle>(c => c.FromFactory(() =>
            new Sedan("BMW", "M3", 2023, $"VIN{Guid.NewGuid():N}"[..17], 50000m, "Black", 4, true)));

        // Create and configure mocks
        UnitOfWorkFactoryMock = new Mock<IUnitOfWorkFactory>();
        UnitOfWorkMock = new Mock<IUnitOfWork>();
        AuctionRepositoryMock = new Mock<IAuctionRepository>();
        LotRepositoryMock = new Mock<ILotRepository>();
        VehicleRepositoryMock = new Mock<IVehicleRepository>();
        NotificationServiceMock = new Mock<INotificationService>();
        BroadcastServiceMock = new Mock<IBroadcastService>();
        SequenceGeneratorMock = new Mock<ISequenceGenerator>();
        AuctionLockManagerMock = new Mock<IAuctionLockManager>();
        LotLockManagerMock = new Mock<ILotLockManager>();

        // Wire up UoW factory to return UoW mock
        UnitOfWorkFactoryMock
            .Setup(f => f.Create())
            .Returns(UnitOfWorkMock.Object);

        // Wire up UoW to return repository mocks
        UnitOfWorkMock.Setup(u => u.Auctions).Returns(AuctionRepositoryMock.Object);
        UnitOfWorkMock.Setup(u => u.Lots).Returns(LotRepositoryMock.Object);
        UnitOfWorkMock.Setup(u => u.Vehicles).Returns(VehicleRepositoryMock.Object);

        // Default lock manager behavior - return real semaphores
        AuctionLockManagerMock
            .Setup(l => l.GetLock(It.IsAny<Guid>()))
            .Returns(() => new SemaphoreSlim(1, 1));

        LotLockManagerMock
            .Setup(l => l.GetLock(It.IsAny<Guid>()))
            .Returns(() => new SemaphoreSlim(1, 1));

        // Default successful commit
        UnitOfWorkMock.Setup(u => u.CommitAsync()).ReturnsAsync(1);
        
        // Register mocks in fixture for injection
        Fixture.Inject(UnitOfWorkFactoryMock.Object);
        Fixture.Inject(UnitOfWorkMock.Object);
        Fixture.Inject(AuctionRepositoryMock.Object);
        Fixture.Inject(LotRepositoryMock.Object);
        Fixture.Inject(VehicleRepositoryMock.Object);
        Fixture.Inject(NotificationServiceMock.Object);
        Fixture.Inject(BroadcastServiceMock.Object);
        Fixture.Inject(SequenceGeneratorMock.Object);
        Fixture.Inject(AuctionLockManagerMock.Object);
        Fixture.Inject(LotLockManagerMock.Object);
    }

    /// <summary>
    /// Creates a valid auction with one lot in Created state.
    /// </summary>
    public Auction CreateAuctionWithLot()
    {
        Auction auction = new("Test Auction", "Description");
        Vehicle vehicle = Fixture.Create<Vehicle>();
        Lot lot = new(auction.Id, vehicle, 10000m, null);
        auction.AddLot(lot);
        return auction;
    }

    /// <summary>
    /// Creates a valid auction with one lot in Active state.
    /// </summary>
    public Auction CreateActiveAuction()
    {
        Auction auction = CreateAuctionWithLot();
        auction.Start();
        return auction;
    }

    /// <summary>
    /// Resets all mock invocations for a fresh test.
    /// </summary>
    public void ResetMocks()
    {
        UnitOfWorkFactoryMock.Invocations.Clear();
        UnitOfWorkMock.Invocations.Clear();
        AuctionRepositoryMock.Invocations.Clear();
        LotRepositoryMock.Invocations.Clear();
        VehicleRepositoryMock.Invocations.Clear();
        NotificationServiceMock.Invocations.Clear();
        BroadcastServiceMock.Invocations.Clear();
        SequenceGeneratorMock.Invocations.Clear();
        AuctionLockManagerMock.Invocations.Clear();
        LotLockManagerMock.Invocations.Clear();
    }

    public void Dispose()
    {
        // Cleanup if needed
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Collection definition for service tests that share the same fixture.
/// </summary>
[CollectionDefinition("ServiceTests")]
public class ServiceTestCollection : ICollectionFixture<ServiceTestFixture>
{
    // This class has no code, and is never created.
    // Its purpose is to be the place to apply [CollectionDefinition]
    // and all the ICollectionFixture<> interfaces.
}