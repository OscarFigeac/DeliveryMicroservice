using Microsoft.EntityFrameworkCore;
using ShipmentService.Data;
using ShipmentService.Models;

namespace ShipmentService.Repositories
{
    public class ShipmentRepository : IShipmentRepository
    {
        private readonly ShipmentDbContext _context;

        public ShipmentRepository(ShipmentDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Order>> GetAllOrdersAsync() =>
        await _context.Orders
            .Include(o => o.Checkpoints.OrderBy(c => c.Timestamp))
            .AsNoTracking()
            .ToListAsync();

        public async Task<Order?> GetOrderByIdAsync(int id) =>
            await _context.Orders
                .Include(o => o.Checkpoints.OrderBy(c => c.Timestamp))
                .FirstOrDefaultAsync(o => o.Id == id);

        public async Task<Order?> GetOrderByTrackingCodeAsync(string trackingCode) =>
            await _context.Orders
                .Include(o => o.Checkpoints.OrderBy(c => c.Timestamp))
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.TrackingCode == trackingCode);

        public async Task AddOrderAsync(Order order) =>
            await _context.Orders.AddAsync(order);

        public void UpdateOrder(Order order) =>
            _context.Orders.Update(order);

        public void DeleteOrder(Order order) =>
            _context.Orders.Remove(order);

        public async Task<IEnumerable<Checkpoint>> GetCheckpointsByOrderIdAsync(int orderId) =>
            await _context.Checkpoints
                .AsNoTracking()
                .Where(c => c.OrderId == orderId)
                .OrderBy(c => c.Timestamp)
                .ToListAsync();

        public async Task<Checkpoint?> GetCheckpointByIdAsync(int id) =>
            await _context.Checkpoints.FirstOrDefaultAsync(c => c.Id == id);

        public async Task AddCheckpointAsync(Checkpoint checkpoint) =>
            await _context.Checkpoints.AddAsync(checkpoint);

        public void UpdateCheckpoint(Checkpoint checkpoint) =>
            _context.Checkpoints.Update(checkpoint);

        public void DeleteCheckpoint(Checkpoint checkpoint) =>
            _context.Checkpoints.Remove(checkpoint);

        public async Task<bool> SaveChangesAsync() =>
            await _context.SaveChangesAsync() > 0;
    }
}
