using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Models;

namespace WebAppECommerce.Data
{
    /// <summary>
    /// Development-only sample data seeder.
    /// Each table is guarded by an AnyAsync() check so seeding is safe and never duplicates data.
    /// </summary>
    public static class DbSeeder
    {
        /// <summary>
        /// Seeds sample categories, products, and customers into an empty development database.
        /// Called from Program.cs only when ASPNETCORE_ENVIRONMENT is Development.
        /// </summary>
        public static async Task SeedDevelopmentDataAsync(AppDbContext db)
        {
            // 1. Seed Categories first so Products can reference their generated CategoryId values.
            if (!await db.Categories.AnyAsync())
            {
                db.Categories.AddRange(
                    new Category
                    {
                        CategoryName = "Electronics",
                        Description = "Laptops, monitors, audio devices, and smart electronics.",
                        IsActive = true
                    },
                    new Category
                    {
                        CategoryName = "Accessories",
                        Description = "Keyboards, mice, cables, hubs, and everyday tech accessories.",
                        IsActive = true
                    },
                    new Category
                    {
                        CategoryName = "Office & Workspace",
                        Description = "Ergonomic stands, lighting, and desk essentials for productivity.",
                        IsActive = true
                    }
                );
                await db.SaveChangesAsync();
            }

            // 2. Seed Products across the three categories.
            if (!await db.Products.AnyAsync())
            {
                var categories = await db.Categories.AsNoTracking().ToListAsync();
                int? electronicsId = categories.FirstOrDefault(c => c.CategoryName == "Electronics")?.Id ?? categories.FirstOrDefault()?.Id;
                int? accessoriesId = categories.FirstOrDefault(c => c.CategoryName == "Accessories")?.Id ?? categories.FirstOrDefault()?.Id;
                int? officeId = categories.FirstOrDefault(c => c.CategoryName == "Office & Workspace")?.Id ?? categories.FirstOrDefault()?.Id;

                db.Products.AddRange(
                    new Product
                    {
                        ProductName = "27\" 4K IPS Studio Monitor",
                        Description = "Ultra-sharp 4K UHD display with USB-C 65W power delivery.",
                        Price = 349.00m,
                        StockQty = 14,
                        CategoryId = electronicsId,
                        IsActive = true,
                        CreatedDT = DateTime.Now
                    },
                    new Product
                    {
                        ProductName = "Noise-Canceling Wireless Headphones",
                        Description = "Over-ear Bluetooth 5.3 headphones with 35-hour battery life.",
                        Price = 129.50m,
                        StockQty = 22,
                        CategoryId = electronicsId,
                        IsActive = true,
                        CreatedDT = DateTime.Now
                    },
                    new Product
                    {
                        ProductName = "Mechanical Keyboard (Hot-Swap)",
                        Description = "Compact 75% tactile mechanical keyboard with white backlight.",
                        Price = 79.00m,
                        StockQty = 18,
                        CategoryId = accessoriesId,
                        IsActive = true,
                        CreatedDT = DateTime.Now
                    },
                    new Product
                    {
                        ProductName = "Ergonomic Wireless Mouse",
                        Description = "Silent dual-mode Bluetooth & 2.4GHz precision mouse.",
                        Price = 34.99m,
                        StockQty = 30,
                        CategoryId = accessoriesId,
                        IsActive = true,
                        CreatedDT = DateTime.Now
                    },
                    new Product
                    {
                        ProductName = "USB-C 8-in-1 Aluminum Hub",
                        Description = "4K HDMI, Gigabit Ethernet, SD card reader, and 100W PD.",
                        Price = 45.00m,
                        StockQty = 3, // Intentionally <= 5 so the Dashboard Low Stock Watchlist displays an example.
                        CategoryId = accessoriesId,
                        IsActive = true,
                        CreatedDT = DateTime.Now
                    },
                    new Product
                    {
                        ProductName = "Adjustable Aluminum Laptop Stand",
                        Description = "Foldable ventilated desk riser compatible with 10\"–17\" laptops.",
                        Price = 28.00m,
                        StockQty = 25,
                        CategoryId = officeId,
                        IsActive = true,
                        CreatedDT = DateTime.Now
                    }
                );
                await db.SaveChangesAsync();
            }

            // 3. Seed sample Customers so Order/Create immediately has selectable buyers.
            if (!await db.Customers.AnyAsync())
            {
                db.Customers.AddRange(
                    new Customer
                    {
                        CustomerId = Guid.NewGuid(),
                        CustomerName = "Sokha Meas",
                        Email = "sokha.meas@example.com",
                        Phone = "012 345 678",
                        Address = "No. 42, Preah Monivong Blvd, Phnom Penh",
                        PasswordHash = HashPlaceholderPassword(),
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow.AddDays(-12)
                    },
                    new Customer
                    {
                        CustomerId = Guid.NewGuid(),
                        CustomerName = "Dara Chan",
                        Email = "dara.chan@example.com",
                        Phone = "098 765 432",
                        Address = "St. 271, Toul Tom Poung, Phnom Penh",
                        PasswordHash = HashPlaceholderPassword(),
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow.AddDays(-9)
                    },
                    new Customer
                    {
                        CustomerId = Guid.NewGuid(),
                        CustomerName = "Sreyneang Pich",
                        Email = "sreyneang.pich@example.com",
                        Phone = "077 224 890",
                        Address = "Borey Peng Huoth, Chbar Ampov, Phnom Penh",
                        PasswordHash = HashPlaceholderPassword(),
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow.AddDays(-5)
                    },
                    new Customer
                    {
                        CustomerId = Guid.NewGuid(),
                        CustomerName = "Vichea Lim",
                        Email = "vichea.lim@example.com",
                        Phone = "015 889 102",
                        Address = "No. 18, Street 51, BKK1, Phnom Penh",
                        PasswordHash = HashPlaceholderPassword(),
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow.AddDays(-2)
                    }
                );
                await db.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Generates a salted PBKDF2-SHA256 hash from random bytes for seeded sample customers
        /// (no weak hard-coded plaintext passwords are stored in the repository).
        /// </summary>
        private static string HashPlaceholderPassword()
        {
            byte[] passwordBytes = RandomNumberGenerator.GetBytes(24);
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(passwordBytes, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }
    }
}
