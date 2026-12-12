using Microsoft.AspNetCore.Mvc;

namespace WLAMS.Controllers
{
    public class HomeController : Controller
    {
        // Home page: project name and a short introduction
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
