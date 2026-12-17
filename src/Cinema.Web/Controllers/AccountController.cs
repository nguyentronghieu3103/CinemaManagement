using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet] public IActionResult Index() => RedirectToAction(nameof(Profile));
        [HttpGet] public IActionResult Dashboard() => RedirectToAction(nameof(Profile));
        [HttpGet] public IActionResult ForgotPassword() => Redirect("/Account/Login?forgot=1");
        [HttpGet] public IActionResult Login() => View();
        [HttpGet] public IActionResult Register() => View();
        [HttpGet] public IActionResult Profile(string? tab)
        {
            ViewBag.ActiveTab = tab ?? "overview";
            return View();
        }
    }
}
