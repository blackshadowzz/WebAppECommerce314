using Microsoft.AspNetCore.Mvc;
using WebAppECommerce.Models;
using WebAppECommerce.Services.CustomerServices;

namespace WebAppECommerce.Controllers
{
    public class CustomerController(ICustomerService customerService) : Controller
    {
        public async Task<IActionResult> Index(string? search = null)
        {
            ViewBag.Search = search;
            var customers = await customerService.GetAllAsync(search);
            return View(customers);
        }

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

        public IActionResult Create()
        {
            return View(new Customer());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer model)
        {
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer model)
        {
            if (model.CustomerId == Guid.Empty)
            {
                return BadRequest();
            }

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
