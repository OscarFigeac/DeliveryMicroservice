using FleetService.DTOs;
using FleetService.Models;
using FleetService.Repositories;
using FleetService.Services;
using Moq;
using Xunit;

namespace DeliveryMicroservices.Tests;

public class FleetManagementServiceTests
{
    private readonly Mock<IFleetRepository> _repoMock;
    private readonly FleetManagementService _sut;

    public FleetManagementServiceTests()
    {
        _repoMock = new Mock<IFleetRepository>();
        _sut = new FleetManagementService(_repoMock.Object);
    }

    [Fact]
    public async Task CreateDepotAsync_NormalizesCodeToUppercase()
    {
        _repoMock.Setup(r => r.GetDepotByCodeAsync("DG-01")).ReturnsAsync((Depot?)null);
        _repoMock.Setup(r => r.AddDepotAsync(It.IsAny<Depot>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var (result, error) = await _sut.CreateDepotAsync(new CreateDepotDto("Drogheda Hub", "Drogheda", " dg-01 "));

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal("DG-01", result!.Code);
        _repoMock.Verify(r => r.AddDepotAsync(It.Is<Depot>(d => d.Code == "DG-01")), Times.Once);
    }

    [Fact]
    public async Task CreateDepotAsync_WhenDuplicateCodeExists_ReturnsError()
    {
        _repoMock.Setup(r => r.GetDepotByCodeAsync("DG-01"))
            .ReturnsAsync(new Depot { Id = 1, Code = "DG-01" });

        var (result, error) = await _sut.CreateDepotAsync(new CreateDepotDto("Duplicate Hub", "Drogheda", "dg-01"));

        Assert.Null(result);
        Assert.Contains("DG-01", error);
        _repoMock.Verify(r => r.AddDepotAsync(It.IsAny<Depot>()), Times.Never);
    }

    [Fact]
    public async Task CreateVehicleAsync_WhenDepotDoesNotExist_ReturnsError()
    {
        _repoMock.Setup(r => r.GetDepotByIdAsync(99)).ReturnsAsync((Depot?)null);

        var (result, error) = await _sut.CreateVehicleAsync(new CreateVehicleDto("261-LH-104", 1200, 99));

        Assert.Null(result);
        Assert.NotNull(error);
        Assert.Contains("Depot with Id 99", error);
        _repoMock.Verify(r => r.AddVehicleAsync(It.IsAny<Vehicle>()), Times.Never);
    }

    [Fact]
    public async Task CreateVehicleAsync_WithValidDepotAndUniqueReg_ReturnsAvailableVehicle()
    {
        _repoMock.Setup(r => r.GetDepotByIdAsync(1))
            .ReturnsAsync(new Depot { Id = 1, Code = "DG-01", Name = "Drogheda Hub", City = "Drogheda" });
        _repoMock.Setup(r => r.GetVehicleByCarRegAsync("261-LH-104")).ReturnsAsync((Vehicle?)null);
        _repoMock.Setup(r => r.AddVehicleAsync(It.IsAny<Vehicle>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var (result, error) = await _sut.CreateVehicleAsync(new CreateVehicleDto("261-lh-104", 1500, 1));

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal("261-LH-104", result!.CarReg);
        Assert.Equal(VehicleStatus.Available, result.Status);
        Assert.Equal("DG-01", result.DepotCode);
    }

    [Fact]
    public async Task UpdateVehicleStatusAsync_WhenVehicleExists_UpdatesStatusAndSaves()
    {
        var vehicle = new Vehicle { Id = 3, CarReg = "252-D-8821", Status = VehicleStatus.Available };
        _repoMock.Setup(r => r.GetVehicleByIdAsync(3)).ReturnsAsync(vehicle);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var success = await _sut.UpdateVehicleStatusAsync(3, VehicleStatus.InTransit);

        Assert.True(success);
        Assert.Equal(VehicleStatus.InTransit, vehicle.Status);
        _repoMock.Verify(r => r.UpdateVehicle(vehicle), Times.Once);
    }
}