using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class BookingController : Controller
    {
        [HttpGet]
        public IActionResult SeatSelection(string? movieId, string? time, string? room, string? date)
        {
            ViewBag.MovieId = movieId ?? "dm4";
            ViewBag.Showtime = time ?? "19:30";
            ViewBag.Room = room ?? "Phòng 01";
            ViewBag.Date = date ?? "04/12";
            return View();
        }
    }
}
