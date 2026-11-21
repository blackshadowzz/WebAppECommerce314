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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // config customer
            modelBuilder.Entity<Customer>()
                .ToTable("Customers");
            base.OnModelCreating(modelBuilder);
        }
    }
}
