using StackExchange.Redis;
using System.ComponentModel.DataAnnotations;

namespace IdentityService.Models
{
    public enum UserRole
    {
        Driver = 0,
        Dispatcher = 1,
        Admin = 2
    }
    public class User
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string HashedPassword { get; set; } = string.Empty;

        [Required]
        public string SecretKey { get; set; } = string.Empty;

        public bool Is2faEnabled { get; set; }

        public UserRole Role { get; set; } = UserRole.Driver;

        //FK: 
        public ICollection<PartnerApiKey> PartnerApiKeys { get; set; } = new List<PartnerApiKey>();
    }
}
