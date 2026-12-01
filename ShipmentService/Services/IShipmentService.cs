using ShipmentService.DTOs;

namespace ShipmentService.Services
{
    public interface IShipmentService
    {
        //Orders
        Task<IEnumerable<OrderResponseDto>> GetAllOrdersAsync();
        Task<OrderResponseDto?> GetOrderByIdAsync(int id);
        Task<OrderResponseDto?> GetOrderByTrackingCodeAsync(string trackingCode);
        Task<OrderResponseDto> CreateOrderAsync(CreateOrderDto dto);
        Task<bool> UpdateOrderAsync(int id, UpdateOrderDto dto);
        Task<(OrderResponseDto? Result, string? Error)> AssignVehicleAsync(int orderId, int vehicleId);
        Task<(OrderResponseDto? Result, string? Error)> MarkOrderDeliveredAsync(int orderId);
        Task<bool> DeleteOrderAsync(int id);

        //Checkpoints
        Task<IEnumerable<CheckpointResponseDto>> GetCheckpointsByOrderIdAsync(int orderId);
        Task<CheckpointResponseDto?> GetCheckpointByIdAsync(int id);
        Task<(CheckpointResponseDto? Result, string? Error)> CreateCheckpointAsync(CreateCheckpointDto dto);
        Task<bool> UpdateCheckpointAsync(int id, UpdateCheckpointDto dto);
        Task<bool> DeleteCheckpointAsync(int id);
    }
}
