using WebAppECommerce.Models;

namespace WebAppECommerce.Services.CustomerServices
{
    /// <summary>
    /// Business logic contract for Customer CRUD operations and email uniqueness validation.
    /// Registered as a Scoped service in Program.cs.
    /// </summary>
    public interface ICustomerService
    {
        /// <summary>Returns all customers, optionally filtered by keyword.</summary>
        Task<List<Customer>> GetAllAsync(string? search = null);

        /// <summary>Returns a single read-only customer by ID, or null if not found.</summary>
        Task<Customer?> GetByIdAsync(Guid id);

        /// <summary>
        /// Checks whether an email address is already registered (case-insensitive).
        /// Pass excludeCustomerId when editing an existing record.
        /// </summary>
        Task<bool> EmailExistsAsync(string email, Guid? excludeCustomerId = null);

        /// <summary>Creates a new customer, trimming inputs and hashing the password if supplied.</summary>
        Task<Customer> CreateAsync(Customer customer);

        /// <summary>Updates an existing customer; returns false if the ID does not exist.</summary>
        Task<bool> UpdateAsync(Customer customer);

        /// <summary>Deletes a customer by ID; returns false if the ID does not exist.</summary>
        Task<bool> DeleteAsync(Guid id);
    }
}
