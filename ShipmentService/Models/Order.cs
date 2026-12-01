using System.ComponentModel.DataAnnotations;

namespace ShipmentService.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(30)]
        public string TrackingCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string RecipientName { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string DestinationAddress { get; set; } = string.Empty;

        [Range(0.1, 50000)]
        public double WeightKg { get; set; }

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        //FK to FleetService.Vehicle
        public int? AssignedVehicleId { get; set; }

        public ICollection<Checkpoint> Checkpoints { get; set; } = new List<Checkpoint>();
    }
}
