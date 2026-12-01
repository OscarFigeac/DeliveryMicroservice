using ShipmentService.Models;

namespace ShipmentService.Repositories
{
    public interface IShipmentRepository
    {
        //Order's CRUD
        Task<IEnumerable<Order>> GetAllOrdersAsync();
        Task<Order?> GetOrderByIdAsync(int id);
        Task<Order?> GetOrderByTrackingCodeAsync(string trackingCode);
        Task AddOrderAsync(Order order);
        void UpdateOrder(Order order);
        void DeleteOrder(Order order);

        //Checkpoint's CRUD
        Task<IEnumerable<Checkpoint>> GetCheckpointsByOrderIdAsync(int orderId);
        Task<Checkpoint?> GetCheckpointByIdAsync(int id);
        Task AddCheckpointAsync(Checkpoint checkpoint);
        void UpdateCheckpoint(Checkpoint checkpoint);
        void DeleteCheckpoint(Checkpoint checkpoint);

        Task<bool> SaveChangesAsync();
    }
}
