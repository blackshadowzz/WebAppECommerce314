using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;

namespace WebAppECommerce.Controllers
{
    public class CategoryController : Controller
    {
        // Register AppDbContext
        // in the CategoryController constructor
        private readonly AppDbContext _context;
        public CategoryController(AppDbContext context)
        {
            _context = context;
        }
        //Action Method
        public async Task<IActionResult> Index(string? search = "")
        {

            var categories = _context.Categories
                .AsQueryable();

            ViewBag.filter = search;
            if (!string.IsNullOrEmpty(search))
            {
                categories = categories.Where(
                    x => x.CategoryName.ToLower()
                    .Contains(search.ToLower()) ||
                    EF.Functions.Like(x.Description, $"%{search}%")
                );
            }
            var data = await categories.ToListAsync();
            return View(data);

        }
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Category model)
        {
            if (ModelState.IsValid)
            {
                _context.Categories.Add(model);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }


        public IActionResult Edit(int id)
        {
            // Lambda expression
            var category = _context.Categories
                .Where(cat => cat.Id == id).FirstOrDefault();
            if (category == null)
            {
                return NotFound();
            }
            return View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Category category)
        {
            if (!await _context.Categories.AnyAsync(x => x.Id == category.Id))
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                _context.Categories.Update(category);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return View(category);

        }
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }


    }
}
