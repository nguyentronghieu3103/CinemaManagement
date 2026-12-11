using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class ShowtimesController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();
    }
}
