using Microsoft.AspNetCore.Mvc;

namespace EventsMVC_MIST450sec01.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Error()
        {
            return Content("Something went wrong. Go back and try again.");
        }
    }
}
