using FleetService.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetService.Data
{
    public class FleetDbContext : DbContext
    {
        public FleetDbContext(DbContextOptions<FleetDbContext> options) : base(options){}

        public DbSet<Depot> Depots => Set<Depot>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Depot>()
            .HasIndex(d => d.Code)
            .IsUnique();

            modelBuilder.Entity<Vehicle>()
                .HasIndex(v => v.CarReg)
                .IsUnique();

            modelBuilder.Entity<Vehicle>()
                .Property(v => v.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            modelBuilder.Entity<Vehicle>()
                .HasOne(v => v.Depot)
                .WithMany(d => d.Vehicles)
                .HasForeignKey(v => v.DepotId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
