using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;

namespace WebAppECommerce.Controllers
{
    public class ProductController(AppDbContext dbContext, IWebHostEnvironment _env) : Controller
    {
        //Default action method
        // List product
        public async Task<ActionResult<List<Product>>> Index(string? search = "")
        {
            var products = dbContext.Products.Include(x => x.Category).AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(x =>
                    EF.Functions.Like(x.ProductName, $"%{search}%") ||
                    EF.Functions.Like(x.Description, $"%{search}%"));
            }

            return View(await products.ToListAsync());
        }

        // Show details view
        public async Task<IActionResult> Details(int id)
        {
            var result = await dbContext.Products
                .AsNoTracking()
                .Include(x => x.Category)
                .FirstOrDefaultAsync(x => x.ProductId == id);

            return View(result);
        }

        // Show product view Create.cshtml
        public IActionResult Create()
        {
            ViewBag.Categories = new SelectList(
                dbContext.Categories.ToList(),
                "Id", "CategoryName"
            );
            return View();
        }
        // For upload image
        [NonAction]
        private async Task<string?> GetImagePath(IFormFile? file)
        {
            var webRootPath = _env.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(_env.ContentRootPath, "wwwroot");
            }

            var imageFolder = Path.Combine(webRootPath, "images");
            Directory.CreateDirectory(imageFolder);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(imageFolder, fileName);

            await using var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await file.CopyToAsync(stream);

            if (!System.IO.File.Exists(filePath))
            {
                throw new IOException($"Image was not saved: {filePath}");
            }

            return "/images/" + fileName;
        }

        // Insert product to database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            if (ModelState.IsValid)
            {
                if (product.ImageFile != null && product.ImageFile.Length > 0)
                {
                    product.ImageUrl = await GetImagePath(product.ImageFile);
                }

                dbContext.Products.Add(product);
                await dbContext.SaveChangesAsync();
                TempData["Success"] = "Product created successfully";
                return RedirectToAction("Index");
            }

            return View(product);
        }


        // Show edit view
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Categories = new SelectList(
                dbContext.Categories.ToList(),
                "Id", "CategoryName"
            );

            var result = await dbContext.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ProductId == id);

            return View(result);
        }

        // Edit product
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product)
        {
            if (ModelState.IsValid)
            {
                if (product.ImageFile != null && product.ImageFile.Length > 0)
                {
                    product.ImageUrl = await GetImagePath(product.ImageFile);
                }

                dbContext.Products.Update(product);
                await dbContext.SaveChangesAsync();
                TempData["Success"] = "Product updated successfully";
                return RedirectToAction("Index");
            }

            return View(product);
        }

        // Delete product
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (id == 0 || id == null)
                {
                    return BadRequest();
                }
                var product = await dbContext.Products
                    .Where(x => x.ProductId == id) //2
                    .FirstOrDefaultAsync();
                //var product = await dbContext.Products.FindAsync(id); //1
                if (product == null)
                {
                    return NotFound();
                }

                dbContext.Products.Remove(product);
                await dbContext.SaveChangesAsync();
                TempData["Success"] = "Product deleted successfully";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting product: " + ex.Message;
                return RedirectToAction("Index");
            }

        }

    }

}
