using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet] public IActionResult Login() => View();
        [HttpGet] public IActionResult Register() => View();
        [HttpGet] public IActionResult Profile(string? tab)
        {
            ViewBag.ActiveTab = tab ?? "overview";
            return View();
        }
    }
}
