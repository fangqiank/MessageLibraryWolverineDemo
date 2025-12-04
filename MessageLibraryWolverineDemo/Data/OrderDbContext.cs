using MessageLibraryWolverineDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace MessageLibraryWolverineDemo.Data
{
    public class OrderDbContext(DbContextOptions<OrderDbContext> options): DbContext(options)
    {
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<MessageProcessingLog> MessageProcessingLogs => Set<MessageProcessingLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(e => e.OrderId);
                entity.Property(e => e.TotalAmount).HasPrecision(18, 2);

                entity.HasMany(e => e.Items)
                    .WithOne()
                    .HasForeignKey(i => i.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.HasKey(e => e.OrderItemId);
                entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            });

            modelBuilder.Entity<MessageProcessingLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ProcessingTimeMs).HasDefaultValue(0);
                entity.HasIndex(e => e.StartedAt);
                entity.HasIndex(e => e.MessageType);
                entity.HasIndex(e => e.IsSuccess);
            });
        }
    }
}
