using Microsoft.AspNetCore.Mvc;
using WebAppECommerce.Models;

namespace WebAppECommerce.Controllers
{
    public class CustomerController : Controller
    {

        // Action Selector: 
        // - ActionName
        // - NonAction
        // - ActionVerb/ HTTP Verb: GET, POST, PUT, PATCH, DELETE
        //      - GET : HttpGet
        //      - POST : HttpPost
        // Attributes:
        public IActionResult Index()
        {
            var data = new
            {
                Name = "Bla Bla ",
                Description = "This Customer page is for managing customer information and related operations."
            };
            Console.WriteLine("Error");
            return View(data);
        }
        public IActionResult Create()
        {
            return View();
        }

        [NonAction]
        public double GetTotal(double price, double tax)
        {
            return price + tax;
        }
        // NonAction
        public ViewResult Detail(int id)
        {
            var data = new Product
            {
                ProductName = "Bla Bla ",
                Description = "This is a sample product.",
                Price = 100,
                StockQty = 10,
                IsActive = true
            };

            return View("~/Views/Customer/Details.cshtml", data);
        }
        [NonAction]
        public string GetHello()
        {
            return "Hello message";
        }
        public PartialViewResult GetData()
        {
            var data = new Product
            {
                ProductName = "Bla Bla ",
                Description = "This is a sample product.",
                Price = 100,
                StockQty = 10,
                IsActive = true
            };
            return PartialView("_CustomerPartial", data);
        }
        public RedirectResult ToYoutube()
        {
            return Redirect("https://www.youtube.com/");
        }
    }
}
