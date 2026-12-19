using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;

namespace WebAppECommerce.Services.CustomerServices
{
    public class CustomerService(AppDbContext dbContext) : ICustomerService
    {
        public async Task<List<Customer>> GetAllAsync(string? search = null)
        {
            var query = dbContext.Customers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                query = query.Where(c =>
                    EF.Functions.Like(c.CustomerName, pattern) ||
                    EF.Functions.Like(c.Email, pattern) ||
                    (c.Phone != null && EF.Functions.Like(c.Phone, pattern)) ||
                    (c.Address != null && EF.Functions.Like(c.Address, pattern)));
            }

            return await query
                .OrderByDescending(c => c.CreatedDate)
                .ToListAsync();
        }

        public async Task<Customer?> GetByIdAsync(Guid id)
        {
            return await dbContext.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerId == id);
        }

        public async Task<bool> EmailExistsAsync(string email, Guid? excludeCustomerId = null)
        {
            var normalizedEmail = email.Trim().ToLower();
            return await dbContext.Customers
                .AsNoTracking()
                .AnyAsync(c =>
                    c.Email.ToLower() == normalizedEmail &&
                    (!excludeCustomerId.HasValue || c.CustomerId != excludeCustomerId.Value));
        }

        public async Task<Customer> CreateAsync(Customer customer)
        {
            customer.CustomerId = customer.CustomerId == Guid.Empty ? Guid.NewGuid() : customer.CustomerId;
            customer.CustomerName = customer.CustomerName.Trim();
            customer.Email = customer.Email.Trim();
            customer.Phone = customer.Phone?.Trim();
            customer.Address = customer.Address?.Trim();
            customer.CreatedDate = DateTime.UtcNow;
            customer.UpdatedDate = null;

            if (!string.IsNullOrWhiteSpace(customer.Password))
            {
                customer.PasswordHash = HashPassword(customer.Password);
            }

            dbContext.Customers.Add(customer);
            await dbContext.SaveChangesAsync();
            return customer;
        }

        public async Task<bool> UpdateAsync(Customer customer)
        {
            var existing = await dbContext.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == customer.CustomerId);

            if (existing is null)
            {
                return false;
            }

            existing.CustomerName = customer.CustomerName.Trim();
            existing.Email = customer.Email.Trim();
            existing.Phone = customer.Phone?.Trim();
            existing.Address = customer.Address?.Trim();
            existing.RoleId = customer.RoleId;
            existing.IsActive = customer.IsActive;
            existing.UpdatedDate = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(customer.Password))
            {
                existing.PasswordHash = HashPassword(customer.Password);
            }

            await dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var existing = await dbContext.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == id);

            if (existing is null)
            {
                return false;
            }

            dbContext.Customers.Remove(existing);
            await dbContext.SaveChangesAsync();
            return true;
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }
    }
}
