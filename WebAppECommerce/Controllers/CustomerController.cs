using Microsoft.AspNetCore.Mvc;
using WebAppECommerce.Models;
using WebAppECommerce.Services.CustomerServices;

namespace WebAppECommerce.Controllers
{
    /// <summary>
    /// Manages full CRUD operations for Customer records via ICustomerService.
    /// </summary>
    public class CustomerController(ICustomerService customerService) : Controller
    {
        /// <summary>
        /// Lists customers with optional keyword search across name, email, phone, and address.
        /// </summary>
        public async Task<IActionResult> Index(string? search = null)
        {
            ViewBag.Search = search;
            var customers = await customerService.GetAllAsync(search);
            return View(customers);
        }

        /// <summary>
        /// Shows full profile details for a single customer.
        /// </summary>
        public async Task<IActionResult> Details(Guid id)
        {
            if (id == Guid.Empty)
            {
                return BadRequest();
            }

            var customer = await customerService.GetByIdAsync(id);
            if (customer is null)
            {
                return NotFound();
            }

            return View(customer);
        }

        /// <summary>
        /// Displays the form to create a new customer.
        /// </summary>
        public IActionResult Create()
        {
            return View(new Customer());
        }

        /// <summary>
        /// Validates and creates a new customer (requires password and unique email).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer model)
        {
            // Password is required on create (not on edit, where leaving it blank keeps the existing password).
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(nameof(Customer.Password), "Password is required.");
            }

            if (!string.IsNullOrWhiteSpace(model.Email) &&
                await customerService.EmailExistsAsync(model.Email))
            {
                ModelState.AddModelError(nameof(Customer.Email), "This email address is already registered.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await customerService.CreateAsync(model);
            TempData["Success"] = "Customer created successfully.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Displays the edit form for an existing customer.
        /// </summary>
        public async Task<IActionResult> Edit(Guid id)
        {
            if (id == Guid.Empty)
            {
                return BadRequest();
            }

            var customer = await customerService.GetByIdAsync(id);
            if (customer is null)
            {
                return NotFound();
            }

            return View(customer);
        }

        /// <summary>
        /// Validates and updates an existing customer while checking email uniqueness against other records.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer model)
        {
            if (model.CustomerId == Guid.Empty)
            {
                return BadRequest();
            }

            // Exclude the current CustomerId so keeping the same email does not fail validation.
            if (!string.IsNullOrWhiteSpace(model.Email) &&
                await customerService.EmailExistsAsync(model.Email, model.CustomerId))
            {
                ModelState.AddModelError(nameof(Customer.Email), "This email address is already registered.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updated = await customerService.UpdateAsync(model);
            if (!updated)
            {
                return NotFound();
            }

            TempData["Success"] = "Customer updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Deletes a customer record (protected by CSRF token via ValidateAntiForgeryToken).
        /// Historical orders retain their data with CustomerId set to NULL.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (id == Guid.Empty)
            {
                return BadRequest();
            }

            try
            {
                var deleted = await customerService.DeleteAsync(id);
                if (!deleted)
                {
                    return NotFound();
                }

                TempData["Success"] = "Customer deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting customer: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
