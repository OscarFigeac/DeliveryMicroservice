using ShipmentService.DTOs;

namespace ShipmentService.Services
{
    public interface IFleetClientService
    {
        Task<ExternalVehicleDto?> GetVehicleByIdAsync(int vehicleId);
        Task<bool> UpdateVehicleStatusAsync(int vehicleId, string status);
    }
}
