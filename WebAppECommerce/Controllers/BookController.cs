using Microsoft.AspNetCore.Mvc;
using WebAppECommerce.Data;

namespace WebAppECommerce.Controllers
{
    public class BookController(BookDbContext dbContext) : Controller
    {

        public IActionResult Index()
        {
            var books = dbContext.Books.ToList();
            return View(books);
        }
    }
}
