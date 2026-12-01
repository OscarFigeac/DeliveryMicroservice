using System.ComponentModel.DataAnnotations;

namespace ShipmentService.Models
{
    public class Checkpoint
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(120)]
        public string Location { get; set; } = string.Empty;

        [Required]
        [MaxLength(250)]
        public string StatusNote { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        //FK
        public int OrderId { get; set; }
        public Order? Order { get; set; }
    }
}
