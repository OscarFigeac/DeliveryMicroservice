using IdentityService.Models;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Data
{
    public class IdentityDbContext : DbContext
    {
        public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) { }
        public DbSet<User> Users => Set<User>();
        public DbSet<PartnerApiKey> PartnerApiKeys => Set<PartnerApiKey>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>() 
                .Property(u => u.Role)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            modelBuilder.Entity<PartnerApiKey>()
                .HasOne(k => k.User)
                .WithMany(u => u.PartnerApiKeys)
                .HasForeignKey(k => k.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
