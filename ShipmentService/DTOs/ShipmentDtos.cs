using ShipmentService.Models;
using System.ComponentModel.DataAnnotations;

namespace ShipmentService.DTOs
{
    public record CreateOrderDto(
    [Required, MaxLength(100)] string RecipientName,
    [Required, MaxLength(200)] string DestinationAddress,
    [Range(0.1, 50000)] double WeightKg
);

    public record UpdateOrderDto(
        [Required, MaxLength(100)] string RecipientName,
        [Required, MaxLength(200)] string DestinationAddress,
        [Range(0.1, 50000)] double WeightKg,
        [Required] OrderStatus Status
    );

    public record CheckpointResponseDto(
        int Id,
        string Location,
        string StatusNote,
        DateTime Timestamp,
        int OrderId
    );

    public record OrderResponseDto(
        int Id,
        string TrackingCode,
        string RecipientName,
        string DestinationAddress,
        double WeightKg,
        OrderStatus Status,
        int? AssignedVehicleId,
        IEnumerable<CheckpointResponseDto> Checkpoints
    );

    public record CreateCheckpointDto(
        [Required] int OrderId,
        [Required, MaxLength(120)] string Location,
        [Required, MaxLength(250)] string StatusNote
    );

    public record UpdateCheckpointDto(
        [Required, MaxLength(120)] string Location,
        [Required, MaxLength(250)] string StatusNote
    );

    // internal method to communicate with FleetService over HTTP
    public record ExternalVehicleDto(
        int Id,
        string CarReg,
        double MaxLoadKg,
        string Status,
        int DepotId,
        string? DepotCode
    );
}
