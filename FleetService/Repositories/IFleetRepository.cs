using FleetService.Models;

namespace FleetService.Repositories
{
    public interface IFleetRepository
    {
        //Depot's CRUD
        Task<IEnumerable<Depot>> GetAllDepotsAsync();
        Task<Depot?> GetDepotByIdAsync(int id);
        Task<Depot?> GetDepotByCodeAsync(string code);
        Task AddDepotAsync(Depot depot);
        void UpdateDepot(Depot depot);
        void DeleteDepot(Depot depot);

        //Vehicle's CRUD
        Task<IEnumerable<Vehicle>> GetAllVehiclesAsync();
        Task<IEnumerable<Vehicle>> GetVehiclesByDepotIdAsync(int depotId);
        Task<Vehicle?> GetVehicleByIdAsync(int id);
        Task<Vehicle?> GetVehicleByCarRegAsync(string carReg);
        Task AddVehicleAsync(Vehicle vehicle);
        void UpdateVehicle(Vehicle vehicle);
        void DeleteVehicle(Vehicle vehicle);

        Task<bool> SaveChangesAsync();
    }
}
