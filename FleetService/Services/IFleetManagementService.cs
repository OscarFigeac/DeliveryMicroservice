using FleetService.DTOs;
using FleetService.Models;

namespace FleetService.Services
{
    public interface IFleetManagementService
    {
        //Depots
        Task<IEnumerable<DepotResponseDto>> GetAllDepotsAsync();
        Task<DepotResponseDto?> GetDepotByIdAsync(int id);
        Task<(DepotResponseDto? Result, string? Error)> CreateDepotAsync(CreateDepotDto dto);
        Task<(bool Success, string? Error)> UpdateDepotAsync(int id, UpdateDepotDto dto);
        Task<bool> DeleteDepotAsync(int id);

        //Vehicles
        Task<IEnumerable<VehicleResponseDto>> GetAllVehiclesAsync();
        Task<IEnumerable<VehicleResponseDto>> GetVehiclesByDepotAsync(int depotId);
        Task<VehicleResponseDto?> GetVehicleByIdAsync(int id);
        Task<(VehicleResponseDto? Result, string? Error)> CreateVehicleAsync(CreateVehicleDto dto);
        Task<(bool Success, string? Error)> UpdateVehicleAsync(int id, UpdateVehicleDto dto);
        Task<bool> UpdateVehicleStatusAsync(int id, VehicleStatus status);
        Task<bool> DeleteVehicleAsync(int id);
    }
}
