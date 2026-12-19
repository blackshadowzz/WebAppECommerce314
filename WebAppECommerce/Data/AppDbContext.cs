using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Models;

namespace WebAppECommerce.Data
{
    /// <summary>
    /// Entity Framework Core database context for the e-commerce store.
    /// Maps domain entities to SQL Server tables and configures relationships/constraints.
    /// </summary>
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Core catalog & CRM tables
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Customer> Customers => Set<Customer>();

        // Sale order header and line-item tables
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderLine> OrderLines => Set<OrderLine>();

        /// <summary>
        /// Configures foreign keys, delete behaviors, column lengths, decimal precision, and indexes.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Order configuration
            modelBuilder.Entity<Order>(entity =>
            {
                // Keep historical orders intact if a customer record is deleted (CustomerId becomes NULL).
                entity.HasOne(o => o.Customer)
                    .WithMany()
                    .HasForeignKey(o => o.CustomerId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Fixed decimal(18,2) precision avoids rounding/truncation for currency values.
                entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
                entity.Property(o => o.PaidAmount).HasPrecision(18, 2);
                entity.Property(o => o.Status).HasMaxLength(50);
                entity.Property(o => o.PaymentMethod).HasMaxLength(50);
                entity.Property(o => o.PaymentStatus).HasMaxLength(50);
                entity.Property(o => o.PaymentReference).HasMaxLength(100);
                entity.Property(o => o.ShippingAddress).HasMaxLength(255);
                entity.Property(o => o.Notes).HasMaxLength(500);
            });

            // OrderLine configuration (many lines belong to one Order)
            modelBuilder.Entity<OrderLine>(entity =>
            {
                // Deleting an Order automatically removes its child OrderLines.
                entity.HasOne(ol => ol.Order)
                    .WithMany(o => o.OrderLines)
                    .HasForeignKey(ol => ol.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Keep past order line records even if the referenced product is later deleted.
                entity.HasOne(ol => ol.Product)
                    .WithMany()
                    .HasForeignKey(ol => ol.ItemId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.Property(ol => ol.UnitPrice).HasPrecision(18, 2);
                entity.Property(ol => ol.SubTotal).HasPrecision(18, 2);
            });

            // Customer configuration
            modelBuilder.Entity<Customer>(entity =>
            {
                entity.ToTable("Customers");
                entity.HasKey(c => c.CustomerId);
                entity.Property(c => c.CustomerName).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Email).IsRequired().HasMaxLength(100);
                entity.HasIndex(c => c.Email).IsUnique(); // Prevent duplicate accounts with the same email.
                entity.Property(c => c.PasswordHash).HasMaxLength(255);
                entity.Property(c => c.Phone).HasMaxLength(20);
                entity.Property(c => c.Address).HasMaxLength(255);
                entity.Property(c => c.IsActive).HasDefaultValue(true);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
