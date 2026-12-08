using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class MoviesController : Controller
    {
        [HttpGet]
        public IActionResult Index(string? tab)
        {
            ViewBag.InitialTab = tab ?? "now";
            return View();
        }

        [HttpGet]
        public IActionResult Details(string id = "dm4")
        {
            ViewBag.MovieId = id;
            return View();
        }
    }
}
