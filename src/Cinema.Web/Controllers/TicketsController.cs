using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class TicketsController : Controller
    {
        [HttpGet]
        public IActionResult Lookup(string? code)
        {
            ViewBag.InitialCode = code ?? "";
            return View();
        }
    }
}
