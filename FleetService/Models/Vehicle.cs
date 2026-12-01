using System.ComponentModel.DataAnnotations;

namespace FleetService.Models
{
    public class Vehicle
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string CarReg { get; set; } = string.Empty;

        [Range(1, 50000)]
        public double MaxLoadKg { get; set; }

        [Required]
        public VehicleStatus Status { get; set; } = VehicleStatus.Available;

        //FK:
        public int DepotId { get; set; }
        public Depot? Depot { get; set; }
    }
}
