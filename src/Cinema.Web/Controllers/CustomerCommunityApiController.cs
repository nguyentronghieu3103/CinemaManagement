using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Cinema.Web.Controllers;

public sealed record CustomerCreateReviewRequest(int Rating, string Content);

[ApiController]
[Route("api/customer/community")]
public sealed class CustomerCommunityApiController(
    CustomerCommunityStore communityStore,
    MovieReviewService movieReviews) : ControllerBase
{
    private const string NotWatched = "Bạn đánh giá được sau khi có vé phim này đã qua cổng soát vé.";
    private const string AlreadyReviewed = "Bạn đã đánh giá phim này. Hãy xóa đánh giá cũ nếu muốn viết lại.";

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpGet("favorites")]
    public async Task<IActionResult> GetFavorites(CancellationToken ct)
    {
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập." });

        var favs = await communityStore.GetFavoritesAsync(userId, ct);
        return Ok(new { favorites = favs });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("favorites/{movieId:int}")]
    public async Task<IActionResult> ToggleFavorite(int movieId, CancellationToken ct)
    {
        if (movieId <= 0)
            return BadRequest(new { message = "Mã phim không hợp lệ." });
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập để lưu phim yêu thích." });

        var (saved, favs) = await communityStore.ToggleFavoriteAsync(userId, movieId, ct);
        return Ok(new { saved, favorites = favs });
    }

    [HttpGet("reviews/{movieId:int}")]
    public async Task<IActionResult> GetReviews(int movieId, CancellationToken ct)
    {
        if (movieId <= 0)
            return BadRequest(new { message = "Mã phim không hợp lệ." });

        var all = await communityStore.GetReviewsAsync(movieId, ct);
        var watchers = await movieReviews.WatchersAsync(movieId, all.Select(r => r.UserAccountId), ct);
        var list = all.Where(r => watchers.Contains(r.UserAccountId)).ToArray();

        var session = await HttpContext.AuthenticateAsync(CustomerAuth.Scheme);
        string? blocked = null;
        if (session.Succeeded && int.TryParse(session.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            blocked = !await movieReviews.HasWatchedAsync(userId, movieId, ct) ? NotWatched
                : list.Any(r => r.UserAccountId == userId) ? AlreadyReviewed
                : null;
        return Ok(new
        {
            movieId,
            count = list.Length,
            rating = list.Length > 0 ? MovieReviewService.Format(list.Average(r => r.Rating)) : null,
            blocked,
            reviews = list
        });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("reviews/{movieId:int}")]
    public async Task<IActionResult> AddReview(int movieId, [FromBody] CustomerCreateReviewRequest req, CancellationToken ct)
    {
        if (movieId <= 0)
            return BadRequest(new { message = "Mã phim không hợp lệ." });
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập để gửi đánh giá." });

        string content = (req.Content ?? string.Empty).Trim();
        if (req.Rating is < 1 or > 5)
            return BadRequest(new { message = "Số sao đánh giá phải từ 1 đến 5." });
        if (content.Length < 5 || content.Length > 500)
            return BadRequest(new { message = "Nội dung đánh giá cần từ 5 đến 500 ký tự." });

        if (!await movieReviews.HasWatchedAsync(userId, movieId, ct))
            return StatusCode(StatusCodes.Status403Forbidden, new { message = NotWatched });

        string author = User.FindFirstValue(ClaimTypes.Name) ?? "Hội viên Storyline";
        var item = await communityStore.AddReviewAsync(movieId, userId, author, req.Rating, content, ct);
        return item is null ? Conflict(new { message = AlreadyReviewed }) : Ok(new { review = item });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpDelete("reviews/{movieId:int}/{reviewId}")]
    public async Task<IActionResult> DeleteReview(int movieId, string reviewId, CancellationToken ct)
    {
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập." });

        bool deleted = await communityStore.DeleteReviewAsync(movieId, reviewId, userId, ct);
        if (!deleted)
            return NotFound(new { message = "Không tìm thấy bình luận hoặc bạn không có quyền xóa." });

        return Ok(new { ok = true });
    }

    private bool TryGetCurrentUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
