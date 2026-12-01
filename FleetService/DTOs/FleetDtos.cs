using FleetService.Models;
using System.ComponentModel.DataAnnotations;

namespace FleetService.DTOs
{
    public record CreateDepotDto(
        [Required, MaxLength(100)] string Name,
        [Required, MaxLength(80)] string City,
        [Required, MaxLength(20)] string Code
    );

    public record UpdateDepotDto(
        [Required, MaxLength(100)] string Name,
        [Required, MaxLength(80)] string City,
        [Required, MaxLength(20)] string Code
    );

    public record DepotResponseDto(
        int Id,
        string Name,
        string City,
        string Code,
        int VehicleCount
    );

    public record CreateVehicleDto(
        [Required, MaxLength(20)] string CarReg,
        [Range(1, 50000)] double MaxLoadKg,
        [Required] int DepotId,
        VehicleStatus Status = VehicleStatus.Available
    );

    public record UpdateVehicleDto(
        [Required, MaxLength(20)] string CarReg,
        [Range(1, 50000)] double MaxLoadKg,
        [Required] VehicleStatus Status,
        [Required] int DepotId
    );

    public record UpdateVehicleStatusDto(
        [Required] VehicleStatus Status
    );

    public record VehicleResponseDto(
        int Id,
        string CarReg,
        double MaxLoadKg,
        VehicleStatus Status,
        int DepotId,
        string? DepotCode
    );
}
