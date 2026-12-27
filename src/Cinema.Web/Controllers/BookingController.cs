using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers
{
    public class BookingController : Controller
    {
        [HttpGet]
        public IActionResult SeatSelection(int? showtimeId, string? movieId, string? time, string? room, string? date)
        {
            if (showtimeId is null or <= 0)
                return RedirectToAction("Index", "Showtimes");
            ViewBag.ShowtimeId = showtimeId ?? 0;
            ViewBag.MovieId = movieId ?? "1";
            ViewBag.Showtime = time ?? "19:30";
            ViewBag.Room = room ?? "Phòng 01";
            ViewBag.Date = date ?? "";
            return View();
        }
    }
}
