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
        public IActionResult Details(string id = "1")
        {
            ViewBag.MovieId = id;
            return View();
        }
    }
}
