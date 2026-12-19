using WebAppECommerce.Models;

namespace WebAppECommerce.Services.CustomerServices
{
    public interface ICustomerService
    {
        Task<List<Customer>> GetAllAsync(string? search = null);
        Task<Customer?> GetByIdAsync(Guid id);
        Task<bool> EmailExistsAsync(string email, Guid? excludeCustomerId = null);
        Task<Customer> CreateAsync(Customer customer);
        Task<bool> UpdateAsync(Customer customer);
        Task<bool> DeleteAsync(Guid id);
    }
}
