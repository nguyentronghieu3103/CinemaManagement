using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Cinema.BLL.Services;

public sealed record CustomerChatRequest(string Message);

public sealed record CustomerChatMovieSuggestionDto(
    int MovieId,
    string Title,
    string Genre,
    string Age,
    string Format,
    string? NextTime,
    string? Room);

public sealed record CustomerChatResponseDto(
    string Reply,
    string PoweredBy,
    IReadOnlyList<CustomerChatMovieSuggestionDto> Suggestions);

public sealed class CustomerAiAssistantService(
    CinemaDbContext db,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration)
{
    public async Task<CustomerChatResponseDto> ChatAsync(string? rawMessage, CancellationToken ct = default)
    {
        string question = (rawMessage ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(question))
            return new("Bạn muốn hỏi về lịch chiếu phim hôm nay, giá vé, combo hay chính sách hoàn vé ạ?", "Storyline Live DB", []);

        if (question.Length > 500)
            question = question[..500];

        DateTime nowUtc = DateTime.UtcNow;
        DateOnly todayLocal = DateOnly.FromDateTime(ToLocal(nowUtc).DateTime);
        DateTime startOfTodayUtc = new DateTimeOffset(todayLocal.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;
        DateTime endOfRangeUtc = startOfTodayUtc.AddDays(3);

        var liveShowtimes = await db.Showtimes.AsNoTracking()
            .Where(s => s.SalesStatus == "OnSale" && s.StartsAtUtc > nowUtc && s.StartsAtUtc < endOfRangeUtc && s.Auditorium.IsActive)
            .OrderBy(s => s.StartsAtUtc)
            .Take(80)
            .Select(s => new
            {
                s.MovieId,
                s.Movie.Title,
                s.Movie.Genre,
                s.Movie.AgeRating,
                s.FormatCode,
                s.StartsAtUtc,
                Room = s.Auditorium.AuditoriumName
            })
            .ToListAsync(ct);

        var liveCombos = await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.ProductId)
            .Take(6)
            .Select(p => new { p.ProductName, Price = p.SalePrice ?? p.ListPrice })
            .ToListAsync(ct);

        // Build top distinct movie suggestions matching the user's query
        string qLower = question.ToLowerInvariant();
        var groupedMovies = liveShowtimes
            .GroupBy(s => s.MovieId)
            .Select(g =>
            {
                var first = g.First();
                var local = ToLocal(first.StartsAtUtc);
                return new CustomerChatMovieSuggestionDto(
                    first.MovieId,
                    first.Title,
                    first.Genre ?? "Điện ảnh",
                    string.IsNullOrWhiteSpace(first.AgeRating) ? "P" : first.AgeRating,
                    string.Join("/", g.Select(x => x.FormatCode).Distinct()),
                    local.ToString("HH:mm dd/MM"),
                    first.Room);
            })
            .ToList();

        var matchedSuggestions = PickRelevantMovies(groupedMovies, qLower).Take(4).ToArray();

        // If Gemini:ApiKey is configured, ask Gemini 2.0 Flash grounded with real SQL Server data!
        string? geminiKey = configuration["Gemini:ApiKey"];
        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            string? geminiReply = await TryAskGeminiAsync(geminiKey.Trim(), question, groupedMovies.Take(12).ToList(), liveCombos.Select(c => $"{c.ProductName}: {c.Price:N0}đ").ToList(), ct);
            if (!string.IsNullOrWhiteSpace(geminiReply))
                return new(geminiReply, "Gemini AI + SQL Server", matchedSuggestions);
        }

        // Built-in SQL-grounded Smart Assistant (works 100% offline/free without API key!)
        string reply = BuildSqlGroundedReply(qLower, groupedMovies, matchedSuggestions, liveCombos.Select(c => $"{c.ProductName} ({c.Price:N0}đ)").ToList());
        return new(reply, "Storyline Live DB", matchedSuggestions);
    }

    private static IEnumerable<CustomerChatMovieSuggestionDto> PickRelevantMovies(
        List<CustomerChatMovieSuggestionDto> all,
        string qLower)
    {
        if (qLower.Contains("gia đình") || qLower.Contains("trẻ em") || qLower.Contains("hoạt hình"))
            return all.Where(m => m.Age is "P" or "K" || m.Genre.Contains("Gia đình", StringComparison.OrdinalIgnoreCase));

        if (qLower.Contains("3d") || qLower.Contains("imax"))
            return all.Where(m => m.Format.Contains("3D", StringComparison.OrdinalIgnoreCase));

        string[] genreHints = ["trinh thám", "tội phạm", "chính kịch", "gia đình", "tình cảm", "giật gân", "lãng mạn", "phiêu lưu", "hành động", "kinh dị", "hài", "viễn tưởng"];
        var matchedGenre = genreHints.FirstOrDefault(g => qLower.Contains(g));
        if (matchedGenre is not null)
        {
            var byGenre = all.Where(m => m.Genre.Contains(matchedGenre, StringComparison.OrdinalIgnoreCase) || m.Title.Contains(matchedGenre, StringComparison.OrdinalIgnoreCase)).ToList();
            if (byGenre.Count > 0) return byGenre;
        }

        return all;
    }

    private static string BuildSqlGroundedReply(
        string q,
        List<CustomerChatMovieSuggestionDto> allMovies,
        CustomerChatMovieSuggestionDto[] picked,
        List<string> combos)
    {
        if (q.Contains("hoàn") || q.Contains("hủy"))
            return "Rạp hỗ trợ yêu cầu hoàn/hủy vé trực tuyến trước giờ chiếu tối thiểu 60 phút (phí xử lý 10.000đ/đơn). Bạn vào mục Tra Cứu Vé (/Tickets/Lookup), nhập mã vé hoặc số điện thoại để gửi yêu cầu nhé!";

        if (q.Contains("combo") || q.Contains("bắp") || q.Contains("nước"))
        {
            string comboText = combos.Count > 0 ? string.Join(", ", combos) : "Combo đôi (125.000đ), Bắp bơ lớn (69.000đ), Cola lớn (45.000đ)";
            return $"Menu bắp nước đang mở bán tại Storyline Cinema gồm: {comboText}. Bạn có thể chọn ở Bước 2 khi đặt vé hoặc mua thêm trực tiếp ở trang Tra Cứu Vé!";
        }

        if (q.Contains("giá") || q.Contains("sinh viên") || q.Contains("u22") || q.Contains("bao nhiêu"))
            return "Giá vé tại Storyline Cinema dao động từ 70.000đ – 145.000đ tùy loại ghế (Thường / VIP / Sweetbox) và định dạng 2D/3D. Hội viên được tích điểm mỗi đơn và đổi 40 điểm giảm ngay 40.000đ!";

        if (q.Contains("địa chỉ") || q.Contains("ở đâu") || q.Contains("hotline") || q.Contains("gửi xe") || q.Contains("bản đồ"))
            return "Storyline Cinema tọa lạc tại 123 Điện Biên Phủ, P.15, Q. Bình Thạnh, TP.HCM (mở cửa 08:00–24:00, hotline 1900 8888). Hầm gửi xe miễn phí 3 giờ đầu khi có mã vé QR!";

        if (picked.Length > 0)
        {
            string intro = q.Contains("3d") || q.Contains("imax")
                ? "Các suất chiếu 3D nổi bật đang mở bán trên hệ thống:"
                : q.Contains("gia đình") || q.Contains("trẻ em")
                    ? "Gợi ý phim phù hợp cho gia đình & trẻ em (nhãn P/K) đang mở bán:"
                    : $"Hiện rạp có {allMovies.Count} phim đang mở bán trong 3 ngày tới. Gợi ý nổi bật cho bạn:";

            var sb = new StringBuilder(intro);
            foreach (var m in picked)
                sb.Append($"\n• {m.Title} ({m.Genre} · {m.Age} · {m.Format} · Suất gần nhất: {m.NextTime} - {m.Room})");
            return sb.ToString();
        }

        return "Bạn có thể xem toàn bộ lịch chiếu cập nhật trực tiếp tại mục Lịch Chiếu hoặc danh sách 1.000 phim tại mục Phim của Storyline Cinema nhé!";
    }

    private async Task<string?> TryAskGeminiAsync(
        string apiKey,
        string question,
        List<CustomerChatMovieSuggestionDto> movies,
        List<string> combos,
        CancellationToken ct)
    {
        try
        {
            string primaryModel = configuration["Gemini:Model"] ?? "gemini-flash-latest";
            string[] models = new[] { primaryModel, "gemini-flash-latest", "gemini-flash-lite-latest" }
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            string context = "Bạn là Trợ Lý ảo thân thiện của rạp Storyline Cinema (123 Điện Biên Phủ, Bình Thạnh, TP.HCM, hotline 1900 8888, mở cửa 08:00-24:00). " +
                             "Trả lời ngắn gọn bằng tiếng Việt (tối đa 4 câu), dựa trên dữ liệu thật sau:\n" +
                             "Phim đang chiếu: " + string.Join("; ", movies.Select(m => $"{m.Title} ({m.Genre}, {m.Age}, {m.Format}, suất {m.NextTime})")) + "\n" +
                             "Bắp nước: " + string.Join(", ", combos) + "\n" +
                             "Chính sách hoàn vé: trước giờ chiếu >= 60 phút, phí 10.000đ.\n" +
                             "Câu hỏi của khách: " + question;

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = context } } }
                }
            };

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            foreach (var model in models)
            {
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey)}";
                using var res = await client.PostAsJsonAsync(url, payload, ct);
                if (!res.IsSuccessStatusCode) continue;

                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
                if (doc.RootElement.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
                {
                    var text = cands[0]
                        .GetProperty("content")
                        .GetProperty("parts")[0]
                        .GetProperty("text")
                        .GetString();
                    if (!string.IsNullOrWhiteSpace(text)) return text.Trim();
                }
            }
        }
        catch
        {
            // Fallback cleanly to SQL-grounded assistant
        }
        return null;
    }

    private static DateTimeOffset ToLocal(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);
}
