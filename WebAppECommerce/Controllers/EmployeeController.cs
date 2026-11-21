using Microsoft.AspNetCore.Mvc;

namespace WebAppECommerce.Controllers
{
    public class EmployeeController : Controller
    {
        public IActionResult Index()
        {
            return Content("<h2>Employee</h2>", "text/html");
        }
        public object GetEmployee()
        {
            var data = new
            {
                Name = "John Doe",
                Position = "Software Engineer",
                Department = "IT",
                Email = "example@example.com"
            };
            return data;
        }

        public string GetName()
        {
            return "Your Name: Bla Bla";
        }
    }
}
