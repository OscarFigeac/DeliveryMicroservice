using System.ComponentModel.DataAnnotations;

namespace IdentityService.Models
{
    public class PartnerApiKey
    {
        public int Id { get; set; }

        [Required]
        public string HashedKey { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string PartnerName { get; set; } = string.Empty;

        public bool IsRevoked { get; set; }

        public DateTime ExpiresAt { get; set; }

        //FK:
        public int UserId { get; set; }
        public User? User { get; set; }
    }
}
