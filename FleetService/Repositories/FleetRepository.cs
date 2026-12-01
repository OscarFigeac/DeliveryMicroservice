using FleetService.Data;
using FleetService.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetService.Repositories
{
    public class FleetRepository : IFleetRepository
    {
        private readonly FleetDbContext _context;

        public FleetRepository(FleetDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Depot>> GetAllDepotsAsync() =>
            await _context.Depots.Include(d => d.Vehicles).AsNoTracking().ToListAsync();

        public async Task<Depot?> GetDepotByIdAsync(int id) =>
            await _context.Depots.Include(d => d.Vehicles).FirstOrDefaultAsync(d => d.Id == id);

        public async Task<Depot?> GetDepotByCodeAsync(string code) =>
            await _context.Depots.FirstOrDefaultAsync(d => d.Code == code);

        public async Task AddDepotAsync(Depot depot) =>
            await _context.Depots.AddAsync(depot);

        public void UpdateDepot(Depot depot) =>
            _context.Depots.Update(depot);

        public void DeleteDepot(Depot depot) =>
            _context.Depots.Remove(depot);

        public async Task<IEnumerable<Vehicle>> GetAllVehiclesAsync() =>
            await _context.Vehicles.Include(v => v.Depot).AsNoTracking().ToListAsync();

        public async Task<IEnumerable<Vehicle>> GetVehiclesByDepotIdAsync(int depotId) =>
            await _context.Vehicles.Include(v => v.Depot).AsNoTracking().Where(v => v.DepotId == depotId).ToListAsync();

        public async Task<Vehicle?> GetVehicleByIdAsync(int id) =>
            await _context.Vehicles.Include(v => v.Depot).FirstOrDefaultAsync(v => v.Id == id);

        public async Task<Vehicle?> GetVehicleByCarRegAsync(string carReg) =>
            await _context.Vehicles.FirstOrDefaultAsync(v => v.CarReg == carReg);

        public async Task AddVehicleAsync(Vehicle vehicle) =>
            await _context.Vehicles.AddAsync(vehicle);

        public void UpdateVehicle(Vehicle vehicle) =>
            _context.Vehicles.Update(vehicle);

        public void DeleteVehicle(Vehicle vehicle) =>
            _context.Vehicles.Remove(vehicle);

        public async Task<bool> SaveChangesAsync() =>
            await _context.SaveChangesAsync() > 0;
    }
}
