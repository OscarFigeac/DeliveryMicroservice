using Microsoft.EntityFrameworkCore;
using ShipmentService.Models;

namespace ShipmentService.Data
{
    public class ShipmentDbContext : DbContext
    {
        public ShipmentDbContext(DbContextOptions<ShipmentDbContext> options) : base(options)
        {
        }
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<Checkpoint> Checkpoints => Set<Checkpoint>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Order>()
            .HasIndex(o => o.TrackingCode)
            .IsUnique();

            modelBuilder.Entity<Order>()
                .Property(o => o.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            modelBuilder.Entity<Checkpoint>()
                .HasOne(c => c.Order)
                .WithMany(o => o.Checkpoints)
                .HasForeignKey(c => c.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
