using FleetService.DTOs;
using FleetService.Models;
using FleetService.Repositories;

namespace FleetService.Services
{
    public class FleetManagementService : IFleetManagementService
    {
        private readonly IFleetRepository _repository;

        public FleetManagementService(IFleetRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<DepotResponseDto>> GetAllDepotsAsync()
        {
            var depots = await _repository.GetAllDepotsAsync();
            return depots.Select(d => new DepotResponseDto(d.Id, d.Name, d.City, d.Code, d.Vehicles.Count));
        }

        public async Task<DepotResponseDto?> GetDepotByIdAsync(int id)
        {
            var depot = await _repository.GetDepotByIdAsync(id);
            return depot == null ? null : new DepotResponseDto(depot.Id, depot.Name, depot.City, depot.Code, depot.Vehicles.Count);
        }

        public async Task<(DepotResponseDto? Result, string? Error)> CreateDepotAsync(CreateDepotDto dto)
        {
            var normalisedCode = dto.Code.Trim().ToUpperInvariant();
            var existing = await _repository.GetDepotByCodeAsync(normalisedCode);
            if (existing != null)
                return (null, $"A depot with code '{normalisedCode}' already exists.");

            var depot = new Depot
            {
                Name = dto.Name.Trim(),
                City = dto.City.Trim(),
                Code = normalisedCode
            };

            await _repository.AddDepotAsync(depot);
            await _repository.SaveChangesAsync();

            return (new DepotResponseDto(depot.Id, depot.Name, depot.City, depot.Code, 0), null);
        }

        public async Task<(bool Success, string? Error)> UpdateDepotAsync(int id, UpdateDepotDto dto)
        {
            var depot = await _repository.GetDepotByIdAsync(id);
            if (depot == null) return (false, null);

            var normalisedCode = dto.Code.Trim().ToUpperInvariant();
            var duplicate = await _repository.GetDepotByCodeAsync(normalisedCode);
            if (duplicate != null && duplicate.Id != id)
                return (false, $"Code '{normalisedCode}' is already in use.");  

            depot.Name = dto.Name.Trim();
            depot.City = dto.City.Trim();
            depot.Code = normalisedCode;

            _repository.UpdateDepot(depot);
            await _repository.SaveChangesAsync();
            return (true, null);
        }

        public async Task<bool> DeleteDepotAsync(int id)
        {
            var depot = await _repository.GetDepotByIdAsync(id);
            if (depot == null) return false;

            _repository.DeleteDepot(depot);
            return await _repository.SaveChangesAsync();
        }

        public async Task<IEnumerable<VehicleResponseDto>> GetAllVehiclesAsync()
        {
            var vehicles = await _repository.GetAllVehiclesAsync();
            return vehicles.Select(MapVehicleToDto);
        }

        public async Task<IEnumerable<VehicleResponseDto>> GetVehiclesByDepotAsync(int depotId)
        {
            var vehicles = await _repository.GetVehiclesByDepotIdAsync(depotId);
            return vehicles.Select(MapVehicleToDto);
        }

        public async Task<VehicleResponseDto?> GetVehicleByIdAsync(int id)
        {
            var vehicle = await _repository.GetVehicleByIdAsync(id);
            return vehicle == null ? null : MapVehicleToDto(vehicle);
        }

        public async Task<(VehicleResponseDto? Result, string? Error)> CreateVehicleAsync(CreateVehicleDto dto)
        {
            var depot = await _repository.GetDepotByIdAsync(dto.DepotId);
            if (depot == null)
                return (null, $"Depot with Id {dto.DepotId} doesn't exist.");

            var normalisedReg = dto.CarReg.Trim().ToUpperInvariant();
            var existing = await _repository.GetVehicleByCarRegAsync(normalisedReg);
            if (existing != null)
                return (null, $"Registration '{normalisedReg}' already exists.");

            var vehicle = new Vehicle
            {
                CarReg = normalisedReg,
                MaxLoadKg = dto.MaxLoadKg,
                Status = dto.Status,
                DepotId = dto.DepotId
            };

            await _repository.AddVehicleAsync(vehicle);
            await _repository.SaveChangesAsync();

            var response = new VehicleResponseDto(vehicle.Id, vehicle.CarReg, vehicle.MaxLoadKg, vehicle.Status, vehicle.DepotId, depot.Code);
            return (response, null);
        }

        public async Task<(bool Success, string? Error)> UpdateVehicleAsync(int id, UpdateVehicleDto dto)
        {
            var vehicle = await _repository.GetVehicleByIdAsync(id);
            if (vehicle == null) return (false, null);

            var depot = await _repository.GetDepotByIdAsync(dto.DepotId);
            if (depot == null)
                return (false, $"Depot with Id {dto.DepotId} does not exist.");

            var normalisedReg = dto.CarReg.Trim().ToUpperInvariant();
            var duplicate = await _repository.GetVehicleByCarRegAsync(normalisedReg);
            if (duplicate != null && duplicate.Id != id)
                return (false, $"Another vehicle already uses registration '{normalisedReg}'.");

            vehicle.CarReg = normalisedReg;
            vehicle.MaxLoadKg = dto.MaxLoadKg;
            vehicle.Status = dto.Status;
            vehicle.DepotId = dto.DepotId;

            _repository.UpdateVehicle(vehicle);
            await _repository.SaveChangesAsync();
            return (true, null);
        }

        public async Task<bool> UpdateVehicleStatusAsync(int id, VehicleStatus status)
        {
            var vehicle = await _repository.GetVehicleByIdAsync(id);
            if (vehicle == null) return false;

            vehicle.Status = status;
            _repository.UpdateVehicle(vehicle);
            return await _repository.SaveChangesAsync();
        }

        public async Task<bool> DeleteVehicleAsync(int id)
        {
            var vehicle = await _repository.GetVehicleByIdAsync(id);
            if (vehicle == null) return false;

            _repository.DeleteVehicle(vehicle);
            return await _repository.SaveChangesAsync();
        }

        private static VehicleResponseDto MapVehicleToDto(Vehicle v) =>
            new(v.Id, v.CarReg, v.MaxLoadKg, v.Status, v.DepotId, v.Depot?.Code);
    }
}
