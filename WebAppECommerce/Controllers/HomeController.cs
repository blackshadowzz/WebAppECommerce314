using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using WebAppECommerce.Data;
using WebAppECommerce.Models;

namespace WebAppECommerce.Controllers
{
    public class HomeController(AppDbContext _dbContext) : Controller
    {
        //Action methods
        public IActionResult Index()
        {
            ViewBag.Message = "Welcome to the E-Commerce Web Application!";
            var data = _dbContext.Categories.AsQueryable().ToList();
            ViewData["Categories"] = data;
            ViewData["CategoryTitle"] = "Get All Categories";
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
