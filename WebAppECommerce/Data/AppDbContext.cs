using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Models;

namespace WebAppECommerce.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Category> Categories => Set<Category>();

        // Product DbSet
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Customer> Customers => Set<Customer>();

        // Order DbSet
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderLine> OrderLines => Set<OrderLine>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Config relationship between Order and OrderLine
            modelBuilder.Entity<OrderLine>()
                .HasOne(ol => ol.Order)
                .WithMany(o => o.OrderLines)
                .HasForeignKey(ol => ol.OrderId);

            //// Order 
            //modelBuilder.Entity<Order>()
            //    .HasMany(o => o.OrderLines)
            //    .WithOne(ol => ol.Order)
            //    .HasForeignKey(ol => ol.OrderId);


            // config customer
            modelBuilder.Entity<Customer>()
                .ToTable("Customers");
            base.OnModelCreating(modelBuilder);
        }
    }
}
