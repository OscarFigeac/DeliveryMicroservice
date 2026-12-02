using Moq;
using ShipmentService.DTOs;
using ShipmentService.Models;
using ShipmentService.Repositories;
using ShipmentService.Services;
using Xunit;

namespace DeliveryMicroservices.Tests;

public class ShipmentManagementServiceTests
{
    private readonly Mock<IShipmentRepository> _repoMock;
    private readonly Mock<IFleetClientService> _fleetClientMock;
    private readonly ShipmentManagementService _sut;

    public ShipmentManagementServiceTests()
    {
        _repoMock = new Mock<IShipmentRepository>();
        _fleetClientMock = new Mock<IFleetClientService>();
        _sut = new ShipmentManagementService(_repoMock.Object, _fleetClientMock.Object);
    }

    [Fact]
    public async Task CreateOrderAsync_GeneratesTrackingCodeAndInitialCheckpoint()
    {
        _repoMock.Setup(r => r.AddOrderAsync(It.IsAny<Order>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var result = await _sut.CreateOrderAsync(
            new CreateOrderDto("Ryan Gosling", "28 West Street, Drogheda", 120.5));

        Assert.StartsWith("FP-", result.TrackingCode);
        Assert.Equal(OrderStatus.Pending, result.Status);
        Assert.Single(result.Checkpoints);
        Assert.Contains("Order", result.Checkpoints.First().Location);
    }

    [Fact]
    public async Task AssignVehicleAsync_WhenOrderExceedsMaxLoad_RejectsWithoutUpdatingFleet()
    {
        var order = new Order
        {
            Id = 1,
            TrackingCode = "FP-20261202-AAAAAA",
            WeightKg = 1400,
            Status = OrderStatus.Pending
        };
        var smallVan = new ExternalVehicleDto(2, "261-LH-104", 850, "Available", 1, "DG-01");

        _repoMock.Setup(r => r.GetOrderByIdAsync(1)).ReturnsAsync(order);
        _fleetClientMock.Setup(f => f.GetVehicleByIdAsync(2)).ReturnsAsync(smallVan);

        var (result, error) = await _sut.AssignVehicleAsync(1, 2);

        Assert.Null(result);
        Assert.Contains("exceeds vehicle 261-LH-104 max capacity", error);
        _fleetClientMock.Verify(f => f.UpdateVehicleStatusAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AssignVehicleAsync_WhenVehicleIsNotAvailable_ReturnsError()
    {
        var order = new Order { Id = 1, WeightKg = 500, Status = OrderStatus.Pending };
        var busyTruck = new ExternalVehicleDto(3, "252-D-8821", 3500, "InTransit", 1, "DG-01");

        _repoMock.Setup(r => r.GetOrderByIdAsync(1)).ReturnsAsync(order);
        _fleetClientMock.Setup(f => f.GetVehicleByIdAsync(3)).ReturnsAsync(busyTruck);

        var (result, error) = await _sut.AssignVehicleAsync(1, 3);

        Assert.Null(result);
        Assert.Contains("InTransit", error);
        _fleetClientMock.Verify(f => f.UpdateVehicleStatusAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AssignVehicleAsync_WithValidVehicleAndCapacity_AssignsOrderAndMarksVehicleInTransit()
    {
        var order = new Order
        {
            Id = 1,
            TrackingCode = "FP-20261202-BBBBBB",
            WeightKg = 1400,
            Status = OrderStatus.Pending
        };
        var truck = new ExternalVehicleDto(3, "252-D-8821", 3500, "Available", 1, "DG-01");

        _repoMock.Setup(r => r.GetOrderByIdAsync(1)).ReturnsAsync(order);
        _fleetClientMock.Setup(f => f.GetVehicleByIdAsync(3)).ReturnsAsync(truck);
        _fleetClientMock.Setup(f => f.UpdateVehicleStatusAsync(3, "InTransit")).ReturnsAsync(true);
        _repoMock.Setup(r => r.AddCheckpointAsync(It.IsAny<Checkpoint>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var (result, error) = await _sut.AssignVehicleAsync(1, 3);

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal(OrderStatus.Assigned, result!.Status);
        Assert.Equal(3, result.AssignedVehicleId);
        _fleetClientMock.Verify(f => f.UpdateVehicleStatusAsync(3, "InTransit"), Times.Once);
        _repoMock.Verify(r => r.AddCheckpointAsync(It.Is<Checkpoint>(c => c.OrderId == 1)), Times.Once);
    }

    [Fact]
    public async Task MarkOrderDeliveredAsync_CompletesOrderAndReleasesVehicleToAvailable()
    {
        var order = new Order
        {
            Id = 1,
            TrackingCode = "FP-20261202-CCCCCC",
            RecipientName = "Boyne Hardware",
            DestinationAddress = "Unit 4, Industrial Estate",
            Status = OrderStatus.Assigned,
            AssignedVehicleId = 3
        };

        _repoMock.Setup(r => r.GetOrderByIdAsync(1)).ReturnsAsync(order);
        _fleetClientMock.Setup(f => f.UpdateVehicleStatusAsync(3, "Available")).ReturnsAsync(true);
        _repoMock.Setup(r => r.AddCheckpointAsync(It.IsAny<Checkpoint>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var (result, error) = await _sut.MarkOrderDeliveredAsync(1);

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal(OrderStatus.Delivered, result!.Status);
        _fleetClientMock.Verify(f => f.UpdateVehicleStatusAsync(3, "Available"), Times.Once);
    }
}