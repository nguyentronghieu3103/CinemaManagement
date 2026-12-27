using Cinema.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer")]
public sealed class CustomerCatalogApiController(
    CustomerMovieService movies,
    CustomerSettingsService settings,
    CustomerPricingService pricing) : ControllerBase
{
    [HttpGet("settings")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<CustomerCinemaSettingsDto>> GetSettings(CancellationToken ct = default)
    {
        return Ok(await settings.GetEffectiveSettingsAsync(ct));
    }

    [HttpGet("ticket-prices")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<CustomerTicketPriceDto[]>> GetTicketPrices(CancellationToken ct = default) =>
        Ok(await pricing.TicketPricesAsync(ct));

    [HttpGet("movies/featured")]
    public async Task<ActionResult<IReadOnlyList<CustomerMovieCardDto>>> GetFeatured(
        [FromQuery] string tab = "now",
        [FromQuery] string? format = null,
        [FromQuery] int take = 8,
        CancellationToken ct = default)
    {
        var items = await movies.GetFeaturedMoviesAsync(tab, format, take, ct);
        return Ok(items);
    }

    [HttpGet("movies")]
    public async Task<ActionResult<CustomerCatalogPageDto>> GetCatalog(
        [FromQuery] string tab = "now",
        [FromQuery] string? format = null,
        [FromQuery] string? genre = null,
        [FromQuery] string? sort = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24,
        CancellationToken ct = default)
    {
        var result = await movies.GetCatalogAsync(tab, format, genre, sort, q, page, pageSize, ct);
        return Ok(result);
    }

    [HttpGet("movies/{movieId:int}")]
    public async Task<ActionResult<CustomerMovieDetailDto>> GetMovieDetails(
        int movieId,
        CancellationToken ct = default)
    {
        var detail = await movies.GetMovieDetailsAsync(movieId, ct);
        if (detail is null) return NotFound(new { message = "Không tìm thấy phim." });
        return Ok(detail);
    }

    [HttpGet("movies/search")]
    public async Task<ActionResult<IReadOnlyList<CustomerMovieSearchItemDto>>> Search(
        [FromQuery] string q = "",
        [FromQuery] int take = 6,
        CancellationToken ct = default)
    {
        var items = await movies.SearchMoviesAsync(q, take, ct);
        return Ok(items);
    }

    [HttpGet("showtimes")]
    public async Task<ActionResult<CustomerScheduleDayDto>> GetShowtimes(
        [FromQuery] string? date = null,
        [FromQuery] string? format = null,
        [FromQuery] string? timeSlot = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(date) && DateOnly.TryParse(date, out var d))
        {
            parsedDate = d;
        }

        try
        {
            var schedule = await movies.GetShowtimesByDateAsync(parsedDate, format, timeSlot, q, ct);
            return Ok(schedule);
        }
        catch (BusinessRuleException ex)
        {
            return Problem(statusCode: ex.Status, detail: ex.Message,
                extensions: new Dictionary<string, object?> { ["code"] = ex.Code });
        }
    }
}
