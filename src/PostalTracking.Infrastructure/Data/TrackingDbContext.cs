using Microsoft.EntityFrameworkCore;
using PostalTracking.Core.Models;

namespace PostalTracking.Infrastructure.Data;

public class TrackingDbContext : DbContext
{
    public TrackingDbContext(DbContextOptions<TrackingDbContext> options) : base(options)
    {
    }

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TrackingCode).IsUnique();
            entity.Property(e => e.TrackingCode).HasMaxLength(32).IsRequired();
            entity.Property(e => e.SenderName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.RecipientName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.RecipientPhone).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CurrentLocation).HasMaxLength(200).IsRequired();

            entity.HasMany(e => e.Events)
                  .WithOne(e => e.Shipment)
                  .HasForeignKey(e => e.ShipmentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShipmentEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TrackingCode);
            entity.Property(e => e.TrackingCode).HasMaxLength(32).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
        });
    }
}
