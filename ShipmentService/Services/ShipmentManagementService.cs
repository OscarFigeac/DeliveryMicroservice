using ShipmentService.DTOs;
using ShipmentService.Models;
using ShipmentService.Repositories;
using System.Security.Cryptography;

namespace ShipmentService.Services
{
    public class ShipmentManagementService : IShipmentService
    {
        private readonly IShipmentRepository _repository;
        private readonly IFleetClientService _fleetClient;

        public ShipmentManagementService(IShipmentRepository repository, IFleetClientService fleetClient)
        {
            _repository = repository;
            _fleetClient = fleetClient;
        }

        public async Task<IEnumerable<OrderResponseDto>> GetAllOrdersAsync()
        {
            var orders = await _repository.GetAllOrdersAsync();
            return orders.Select(MapOrderToDto);
        }

        public async Task<OrderResponseDto?> GetOrderByIdAsync(int id)
        {
            var order = await _repository.GetOrderByIdAsync(id);
            return order is null ? null : MapOrderToDto(order);
        }

        public async Task<OrderResponseDto?> GetOrderByTrackingCodeAsync(string trackingCode)
        {
            var order = await _repository.GetOrderByTrackingCodeAsync(trackingCode.Trim().ToUpperInvariant());
            return order is null ? null : MapOrderToDto(order);
        }

        public async Task<OrderResponseDto> CreateOrderAsync(CreateOrderDto dto)
        {
            var trackingCode = $"FP-{DateTime.UtcNow:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(3))}";

            var order = new Order
            {
                TrackingCode = trackingCode,
                RecipientName = dto.RecipientName.Trim(),
                DestinationAddress = dto.DestinationAddress.Trim(),
                WeightKg = dto.WeightKg,
                Status = OrderStatus.Pending
            };

            order.Checkpoints.Add(new Checkpoint
            {
                Location = "Order",
                StatusNote = "Shipment registered. Waiting for vehicle.",
                Timestamp = DateTime.UtcNow
            });

            await _repository.AddOrderAsync(order);
            await _repository.SaveChangesAsync();

            return MapOrderToDto(order);
        }

        public async Task<bool> UpdateOrderAsync(int id, UpdateOrderDto dto)
        {
            var order = await _repository.GetOrderByIdAsync(id);
            if (order is null) return false;

            order.RecipientName = dto.RecipientName.Trim();
            order.DestinationAddress = dto.DestinationAddress.Trim();
            order.WeightKg = dto.WeightKg;
            order.Status = dto.Status;

            _repository.UpdateOrder(order);
            return await _repository.SaveChangesAsync();
        }

        public async Task<(OrderResponseDto? Result, string? Error)> AssignVehicleAsync(int orderId, int vehicleId)
        {
            var order = await _repository.GetOrderByIdAsync(orderId);
            if (order is null)
                return (null, $"Order with Id {orderId} does not exist.");

            if (order.Status == OrderStatus.Delivered)
                return (null, "Cannot assign a vehicle to an order that is already delivered.");

            var vehicle = await _fleetClient.GetVehicleByIdAsync(vehicleId);
            if (vehicle is null)
                return (null, $"Vehicle with Id {vehicleId} does not exist in FleetService.");

            if (!string.Equals(vehicle.Status, "Available", StringComparison.OrdinalIgnoreCase))
                return (null, $"Vehicle {vehicle.CarReg} is currently '{vehicle.Status}' and cannot be dispatched.");

            if (order.WeightKg > vehicle.MaxLoadKg)
                return (null, $"Order weight ({order.WeightKg} kg) exceeds vehicle {vehicle.CarReg} max capacity ({vehicle.MaxLoadKg} kg).");

            var fleetUpdated = await _fleetClient.UpdateVehicleStatusAsync(vehicleId, "InTransit");
            if (!fleetUpdated)
                return (null, "Failed to reserve a vehicle.");

            order.AssignedVehicleId = vehicleId;
            order.Status = OrderStatus.Assigned;

            await _repository.AddCheckpointAsync(new Checkpoint
            {
                OrderId = order.Id,
                Location = vehicle.DepotCode ?? "Regional Depot",
                StatusNote = $"Assigned to vehicle {vehicle.CarReg}.",
                Timestamp = DateTime.UtcNow
            });

            _repository.UpdateOrder(order);
            await _repository.SaveChangesAsync();

            var updatedOrder = await _repository.GetOrderByIdAsync(order.Id);
            return (MapOrderToDto(updatedOrder!), null);
        }

        public async Task<(OrderResponseDto? Result, string? Error)> MarkOrderDeliveredAsync(int orderId)
        {
            var order = await _repository.GetOrderByIdAsync(orderId);
            if (order is null)
                return (null, $"Order with Id {orderId} does not exist.");

            if (order.Status == OrderStatus.Delivered)
                return (null, "Order is already marked as Delivered.");

            if (order.AssignedVehicleId.HasValue)
            {
                await _fleetClient.UpdateVehicleStatusAsync(order.AssignedVehicleId.Value, "Available");
            }

            order.Status = OrderStatus.Delivered;

            await _repository.AddCheckpointAsync(new Checkpoint
            {
                OrderId = order.Id,
                Location = order.DestinationAddress,
                StatusNote = $"Delivered to recipient ({order.RecipientName}).",
                Timestamp = DateTime.UtcNow
            });

            _repository.UpdateOrder(order);
            await _repository.SaveChangesAsync();

            var updatedOrder = await _repository.GetOrderByIdAsync(order.Id);
            return (MapOrderToDto(updatedOrder!), null);
        }

        public async Task<bool> DeleteOrderAsync(int id)
        {
            var order = await _repository.GetOrderByIdAsync(id);
            if (order is null) return false;

            if (order.AssignedVehicleId.HasValue && order.Status == OrderStatus.Assigned)
            {
                await _fleetClient.UpdateVehicleStatusAsync(order.AssignedVehicleId.Value, "Available");
            }

            _repository.DeleteOrder(order);
            return await _repository.SaveChangesAsync();
        }

        public async Task<IEnumerable<CheckpointResponseDto>> GetCheckpointsByOrderIdAsync(int orderId)
        {
            var checkpoints = await _repository.GetCheckpointsByOrderIdAsync(orderId);
            return checkpoints.Select(MapCheckpointToDto);
        }

        public async Task<CheckpointResponseDto?> GetCheckpointByIdAsync(int id)
        {
            var checkpoint = await _repository.GetCheckpointByIdAsync(id);
            return checkpoint is null ? null : MapCheckpointToDto(checkpoint);
        }

        public async Task<(CheckpointResponseDto? Result, string? Error)> CreateCheckpointAsync(CreateCheckpointDto dto)
        {
            var order = await _repository.GetOrderByIdAsync(dto.OrderId);
            if (order is null)
                return (null, $"Order with ID {dto.OrderId} does not exist.");

            var checkpoint = new Checkpoint
            {
                OrderId = dto.OrderId,
                Location = dto.Location.Trim(),
                StatusNote = dto.StatusNote.Trim(),
                Timestamp = DateTime.UtcNow
            };

            await _repository.AddCheckpointAsync(checkpoint);
            await _repository.SaveChangesAsync();

            return (MapCheckpointToDto(checkpoint), null);
        }

        public async Task<bool> UpdateCheckpointAsync(int id, UpdateCheckpointDto dto)
        {
            var checkpoint = await _repository.GetCheckpointByIdAsync(id);
            if (checkpoint is null) return false;

            checkpoint.Location = dto.Location.Trim();
            checkpoint.StatusNote = dto.StatusNote.Trim();

            _repository.UpdateCheckpoint(checkpoint);
            return await _repository.SaveChangesAsync();
        }

        public async Task<bool> DeleteCheckpointAsync(int id)
        {
            var checkpoint = await _repository.GetCheckpointByIdAsync(id);
            if (checkpoint is null) return false;

            _repository.DeleteCheckpoint(checkpoint);
            return await _repository.SaveChangesAsync();
        }

        //mapping methods 
        private static OrderResponseDto MapOrderToDto(Order o) =>
            new(
                o.Id,
                o.TrackingCode,
                o.RecipientName,
                o.DestinationAddress,
                o.WeightKg,
                o.Status,
                o.AssignedVehicleId,
                o.Checkpoints.Select(MapCheckpointToDto).ToList()
            );

        private static CheckpointResponseDto MapCheckpointToDto(Checkpoint c) =>
            new(c.Id, c.Location, c.StatusNote, c.Timestamp, c.OrderId);
    }
}
