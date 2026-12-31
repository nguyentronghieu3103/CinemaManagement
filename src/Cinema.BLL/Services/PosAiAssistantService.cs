using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Cinema.BLL.Services;

public sealed partial class PosAiAssistantService(
    CinemaDbContext db,
    PosShowtimeService showtimeService,
    PosConcessionService concessionService,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<PosAiAssistantService> logger)
{
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    [GeneratedRegex(@"(\d+)\s*(?:vé|ghế|chỗ|người|cặp|đôi|ticket|tickets|seat|seats)", RegexOptions.IgnoreCase)]
    private static partial Regex SeatCountRegex();

    [GeneratedRegex(@"(\d{1,2})\s*(?:h|g|:)(\d{2})?", RegexOptions.IgnoreCase)]
    private static partial Regex HourHintRegex();

    private sealed record CandidateShowtime(
        int ShowtimeId,
        int MovieId,
        string MovieTitle,
        string Genre,
        string AgeRating,
        string? PosterUrl,
        DateTimeOffset StartsAtLocal,
        string AuditoriumName,
        string FormatCode,
        int SeatsRemaining,
        int TotalSeats);

    private sealed record ParsedProductIntent(int ProductId, int Quantity);

    private sealed record ParsedQuickOrderIntent(
        int? ShowtimeId,
        int SeatCount,
        string SeatType,
        string RowPreference,
        List<ParsedProductIntent> Products,
        string? Summary);

    public async Task<PosAiQuickOrderResult> QuickOrderAsync(
        int employeeId,
        PosAiQuickOrderRequest request,
        CancellationToken ct = default)
    {
        string prompt = (request.Prompt ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return new(false,
                "Nhập yêu cầu của khách (VD: \"2 ghế VIP phim Coco tối nay + 1 combo\").",
                "POS Copilot");
        }

        if (prompt.Length > 300)
            prompt = prompt[..300];

        DateTime nowUtc = DateTime.UtcNow;
        DateOnly todayLocal = DateOnly.FromDateTime(new DateTimeOffset(nowUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DateTime);
        DateOnly baseDate = request.PreferredDate ?? todayLocal;
        DateOnly startDate = baseDate < todayLocal ? todayLocal : baseDate;

        DateTime fromUtc = new DateTimeOffset(todayLocal.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;
        DateTime untilUtc = new DateTimeOffset(startDate.AddDays(4).ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;

        var rawShowtimes = await db.Showtimes.AsNoTracking().ForSaleAt(db, nowUtc)
            .Where(s => s.StartsAtUtc >= fromUtc && s.StartsAtUtc < untilUtc)
            .OrderBy(s => s.StartsAtUtc)
            .Take(80)
            .Select(s => new
            {
                s.ShowtimeId,
                s.MovieId,
                s.Movie.Title,
                s.Movie.Genre,
                s.Movie.AgeRating,
                s.Movie.PosterUrl,
                s.StartsAtUtc,
                s.Auditorium.AuditoriumName,
                s.FormatCode,
                SoldOrBlockedCount = db.ShowtimeSeats.WithVisibleLayout().Count(ss =>
                    ss.ShowtimeId == s.ShowtimeId &&
                    (ss.IsBlocked || !ss.Seat.IsActive || ss.HoldUntilUtc > nowUtc ||
                     db.Tickets.Any(t => t.ShowtimeId == ss.ShowtimeId && t.SeatId == ss.SeatId && t.CancelledAtUtc == null))),
                TotalSeats = db.Seats.WithVisibleLayout().Count(seat => seat.AuditoriumId == s.AuditoriumId)
            })
            .ToListAsync(ct);

        var candidates = rawShowtimes
            .Select(s => new CandidateShowtime(
                s.ShowtimeId,
                s.MovieId,
                s.Title,
                s.Genre,
                s.AgeRating,
                s.PosterUrl,
                new DateTimeOffset(s.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset),
                s.AuditoriumName,
                s.FormatCode,
                Math.Max(0, s.TotalSeats - s.SoldOrBlockedCount),
                s.TotalSeats))
            .Where(s => s.SeatsRemaining > 0)
            .ToList();

        if (candidates.Count == 0)
        {
            return new(false,
                "Hiện chưa có suất chiếu nào còn ghế trống đang mở bán trong vài ngày tới.",
                "POS Live DB");
        }

        var products = (await concessionService.GetCatalogAsync(employeeId, null, ct))
            .Where(p => p.AvailableQuantity > 0)
            .ToList();

        // 1. Parse natural language intent via LLM (Groq 120B -> Llama 70B -> Gemini) or deterministic fallback
        var (intent, poweredBy) = await ParseIntentWithAiAsync(prompt, todayLocal, baseDate, candidates, products, ct);
        intent ??= ParseIntentDeterministically(prompt, todayLocal, baseDate, candidates, products);

        // 2. Resolve target showtime
        CandidateShowtime? chosenShowtime = intent.ShowtimeId is { } id
            ? candidates.FirstOrDefault(c => c.ShowtimeId == id)
            : null;
        chosenShowtime ??= ResolveFallbackShowtime(prompt, todayLocal, baseDate, candidates);

        if (chosenShowtime is null)
        {
            return new(false,
                "Không tìm thấy suất chiếu phù hợp với yêu cầu. Vui lòng nêu rõ tên phim hoặc khung giờ.",
                poweredBy);
        }

        // 3. Load live seat map & run Smart Contiguous Seat Picker
        var seatMap = await showtimeService.GetSeatMapAsync(chosenShowtime.ShowtimeId, ct);
        if (seatMap is null)
        {
            return new(false,
                $"Suất chiếu {chosenShowtime.MovieTitle} ({chosenShowtime.StartsAtLocal:HH:mm}) vừa đóng bán. Vui lòng thử suất khác.",
                poweredBy);
        }

        int desiredSeats = Math.Clamp(intent.SeatCount, 1, 8);
        string seatType = NormalizeSeatType(intent.SeatType);
        string rowPref = NormalizeRowPreference(intent.RowPreference);

        var (pickedSeats, usedFallbackType) = PickBestContiguousSeats(seatMap, desiredSeats, seatType, rowPref);
        if (pickedSeats.Count == 0)
        {
            return new(false,
                $"Suất {chosenShowtime.MovieTitle} ({chosenShowtime.StartsAtLocal:HH:mm dd/MM}) không đủ {desiredSeats} ghế trống liền kề hợp lệ.",
                poweredBy);
        }

        // 4. Resolve suggested concession products (clamped to live stock)
        var productMap = products.ToDictionary(p => p.ProductId);
        var suggestedProducts = new List<PosAiQuickOrderProductDto>();
        foreach (var item in intent.Products)
        {
            if (item.Quantity <= 0 || !productMap.TryGetValue(item.ProductId, out var product))
                continue;
            int qty = (int)Math.Min(item.Quantity, Math.Min(product.AvailableQuantity, 10));
            if (qty > 0 && suggestedProducts.All(s => s.ProductId != product.ProductId))
            {
                suggestedProducts.Add(new PosAiQuickOrderProductDto(product.ProductId, product.Name, qty, product.Price));
            }
        }

        decimal ticketTotal = pickedSeats.Sum(s => s.Price.GetValueOrDefault());
        decimal productTotal = suggestedProducts.Sum(p => p.UnitPrice * p.Quantity);
        string[] seatCodes = pickedSeats.Select(s => s.Code).ToArray();
        int[] seatIds = pickedSeats.Select(s => s.SeatId).ToArray();

        string seatListText = string.Join(", ", seatCodes);
        string typeNote = usedFallbackType && seatType != "Any"
            ? $" (không đủ ghế {seatType} liền kề nên tự chọn ghế trống đẹp nhất)"
            : string.Empty;
        string productNote = suggestedProducts.Count > 0
            ? $" · Sẽ tự thêm ở bước Bắp nước: {string.Join(", ", suggestedProducts.Select(p => $"{p.Quantity}x {p.Name}"))}."
            : string.Empty;

        string summaryMessage =
            $"Đã chọn {pickedSeats.Count} ghế [{seatListText}] — {chosenShowtime.MovieTitle} ({chosenShowtime.StartsAtLocal:HH:mm dd/MM}, {chosenShowtime.AuditoriumName}){typeNote}.{productNote}";

        return new PosAiQuickOrderResult(
            Success: true,
            Message: summaryMessage,
            PoweredBy: poweredBy,
            MovieId: chosenShowtime.MovieId,
            MovieTitle: chosenShowtime.MovieTitle,
            PosterUrl: chosenShowtime.PosterUrl,
            ShowtimeId: chosenShowtime.ShowtimeId,
            StartsAt: chosenShowtime.StartsAtLocal,
            AuditoriumName: chosenShowtime.AuditoriumName,
            FormatCode: chosenShowtime.FormatCode,
            SeatsRemaining: chosenShowtime.SeatsRemaining,
            TotalSeats: chosenShowtime.TotalSeats,
            SelectedSeatIds: seatIds,
            SelectedSeatCodes: seatCodes,
            SuggestedProducts: suggestedProducts,
            EstimatedTicketTotal: ticketTotal,
            EstimatedProductTotal: productTotal);
    }

    // =========================================================================
    // SMART CONTIGUOUS SEAT PICKER (100% Rule-Safe: Zero Gaps, Avoids Orphans)
    // =========================================================================
    private static (List<PosShowtimeSeat> Seats, bool UsedFallbackType) PickBestContiguousSeats(
        PosShowtimeSeatMap map,
        int desiredCount,
        string preferredSeatType,
        string rowPreference)
    {
        if (preferredSeatType != "Any")
        {
            var typed = FindBestBlock(map, desiredCount, preferredSeatType, rowPreference);
            if (typed.Count > 0)
                return (typed, false);
        }

        var any = FindBestBlock(map, desiredCount, "Any", rowPreference);
        return (any, preferredSeatType != "Any");
    }

    private static List<PosShowtimeSeat> FindBestBlock(
        PosShowtimeSeatMap map,
        int count,
        string seatTypeFilter,
        string rowPreference)
    {
        double targetRow = rowPreference switch
        {
            "front" => 1.5,
            "back" => Math.Max(1, map.RowCount - 0.5),
            _ => Math.Max(1, map.RowCount * 0.58)
        };
        double centerCol = (map.ColumnCount + 1) / 2.0;

        List<PosShowtimeSeat>? bestBlock = null;
        double bestScore = double.MaxValue;

        foreach (var rowGroup in map.Seats.GroupBy(s => s.Row))
        {
            var rowSeats = rowGroup.OrderBy(s => s.Column).ToList();
            if (rowSeats.Count < count)
                continue;

            for (int start = 0; start <= rowSeats.Count - count; start++)
            {
                var block = new List<PosShowtimeSeat>(count);
                bool valid = true;

                for (int i = 0; i < count; i++)
                {
                    var seat = rowSeats[start + i];
                    if (seat.Availability != PosSeatAvailability.Available || !seat.Price.HasValue)
                    {
                        valid = false;
                        break;
                    }

                    if (seatTypeFilter != "Any" &&
                        !string.Equals(seat.SeatType, seatTypeFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        valid = false;
                        break;
                    }

                    if (i > 0)
                    {
                        var prev = rowSeats[start + i - 1];
                        int prevSpan = prev.ColumnSpan ?? (prev.SeatType == "Sweetbox" ? 2 : 1);
                        if (seat.Column != prev.Column + prevSpan)
                        {
                            valid = false;
                            break;
                        }
                    }

                    block.Add(seat);
                }

                if (!valid)
                    continue;

                var blockIds = block.Select(s => s.SeatId).ToHashSet();
                if (PosSeatSelectionRules.FindGaps(map.Seats, blockIds).Count > 0)
                    continue;

                // Score: lower is better
                double rowDist = Math.Abs(rowGroup.Key - targetRow) * 2.2;
                double blockCenter = block.Average(s => s.Column + ((s.ColumnSpan ?? 1) - 1) / 2.0);
                double colDist = Math.Abs(blockCenter - centerCol) * 1.4;

                // Penalize creating single orphan seats on left or right
                double orphanPenalty = 0;
                if (LeavesSingleOrphan(rowSeats, start - 1, -1))
                    orphanPenalty += 8.0;
                if (LeavesSingleOrphan(rowSeats, start + count, +1))
                    orphanPenalty += 8.0;

                // Slight preference for uniform seat type within a block
                double mixedTypePenalty = block.Select(s => s.SeatType).Distinct().Count() > 1 ? 3.5 : 0;

                double totalScore = rowDist + colDist + orphanPenalty + mixedTypePenalty;
                if (totalScore < bestScore)
                {
                    bestScore = totalScore;
                    bestBlock = block;
                }
            }
        }

        return bestBlock ?? [];
    }

    private static bool LeavesSingleOrphan(List<PosShowtimeSeat> rowSeats, int neighborIndex, int step)
    {
        if (neighborIndex < 0 || neighborIndex >= rowSeats.Count)
            return false;

        var neighbor = rowSeats[neighborIndex];
        if (neighbor.Availability != PosSeatAvailability.Available)
            return false;

        int beyondIndex = neighborIndex + step;
        if (beyondIndex < 0 || beyondIndex >= rowSeats.Count)
            return true; // edge seat left alone

        var beyond = rowSeats[beyondIndex];
        bool contiguous = step < 0
            ? beyond.Column + (beyond.ColumnSpan ?? 1) == neighbor.Column
            : neighbor.Column + (neighbor.ColumnSpan ?? 1) == beyond.Column;

        return !contiguous || beyond.Availability != PosSeatAvailability.Available;
    }

    // =========================================================================
    // LLM INTENT PARSER (Groq 120B -> Llama 70B -> Gemini -> Local Fallback)
    // =========================================================================
    private async Task<(ParsedQuickOrderIntent? Intent, string PoweredBy)> ParseIntentWithAiAsync(
        string prompt,
        DateOnly todayLocal,
        DateOnly preferredDate,
        List<CandidateShowtime> candidates,
        List<PosConcessionProduct> products,
        CancellationToken ct)
    {
        string systemPrompt = BuildQuickOrderSystemPrompt(todayLocal, preferredDate, candidates, products);

        string? groqKey = configuration["AiAssistant:ApiKey"];
        if (!string.IsNullOrWhiteSpace(groqKey))
        {
            var (json, model) = await TryCallGroqJsonAsync(groqKey, systemPrompt, prompt, ct);
            if (!string.IsNullOrWhiteSpace(json) && TryParseIntentJson(json, out var parsed))
                return (parsed, model);
        }

        string? geminiKey = configuration["Gemini:ApiKey"];
        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            var json = await TryCallGeminiJsonAsync(geminiKey, systemPrompt, prompt, ct);
            if (!string.IsNullOrWhiteSpace(json) && TryParseIntentJson(json, out var parsed))
                return (parsed, "Gemini Flash");
        }

        return (null, "POS Smart Parser");
    }

    private static string BuildQuickOrderSystemPrompt(
        DateOnly todayLocal,
        DateOnly preferredDate,
        List<CandidateShowtime> candidates,
        List<PosConcessionProduct> products)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là bộ phân tích lệnh bán vé nhanh cho nhân viên quầy rạp chiếu phim Storyline Cinema.");
        sb.AppendLine($"Hôm nay là {todayLocal:yyyy-MM-dd}. Ngày nhân viên đang mở trên màn hình là {preferredDate:yyyy-MM-dd}.");
        sb.AppendLine("Nhiệm vụ: Đọc câu yêu cầu ngắn của nhân viên và trả về DUY NHẤT 1 JSON object hợp lệ (KHÔNG markdown, KHÔNG giải thích ngoài JSON):");
        sb.AppendLine("""
        {
          "showtimeId": 123,
          "seatCount": 2,
          "seatType": "Standard" | "VIP" | "Sweetbox" | "Any",
          "rowPreference": "middle" | "front" | "back" | "any",
          "products": [{ "productId": 5, "quantity": 1 }],
          "summary": "Tóm tắt ngắn"
        }
        """);
        sb.AppendLine("Quy tắc:");
        sb.AppendLine("- Chọn showtimeId CHÍNH XÁC từ danh sách bên dưới khớp nhất với tên phim/thể loại/độ tuổi/khung giờ/định dạng (2D/3D) và ngày yêu cầu.");
        sb.AppendLine("- Nếu khách nói 'tối nay' -> ưu tiên suất từ 18:00 trở đi hôm nay; 'chiều' -> 13:00-17:59; 'sáng' -> trước 12:00; 'ngày mai' -> ngày hôm sau.");
        sb.AppendLine("- Nếu khách chọn ghế đôi/Sweetbox cho 2 người hoặc '1 ghế đôi' -> seatType=\"Sweetbox\", seatCount=1 (mỗi ghế Sweetbox ngồi 2 người). Nếu nói '2 ghế đôi' -> seatCount=2.");
        sb.AppendLine("- Nếu không nhắc loại ghế -> seatType=\"Any\". Nếu không nhắc số ghế -> seatCount=2.");
        sb.AppendLine("- Chỉ thêm products nếu yêu cầu có nhắc bắp/nước/combo/snack, dùng đúng productId trong danh sách.");
        sb.AppendLine();
        sb.AppendLine("=== SUẤT CHIẾU ĐANG MỞ BÁN ===");
        foreach (var s in candidates.Take(45))
        {
            sb.AppendLine($"ID={s.ShowtimeId} | Phim=\"{s.MovieTitle}\" | Thể loại={s.Genre} | Nhãn={s.AgeRating} | Giờ={s.StartsAtLocal:yyyy-MM-dd HH:mm} | Phòng={s.AuditoriumName} | Định dạng={s.FormatCode} | Trống={s.SeatsRemaining}");
        }

        sb.AppendLine();
        sb.AppendLine("=== BẮP NƯỚC / COMBO ĐANG BÁN ===");
        foreach (var p in products.Take(25))
        {
            sb.AppendLine($"ID={p.ProductId} | Tên=\"{p.Name}\" | Loại={p.Category} | Giá={p.Price.ToString("N0", ViCulture)}đ | Tồn={p.AvailableQuantity}");
        }

        return sb.ToString();
    }

    private async Task<(string? Text, string Model)> TryCallGroqJsonAsync(
        string apiKey, string systemPrompt, string userPrompt, CancellationToken ct)
    {
        try
        {
            string baseUrl = (configuration["AiAssistant:BaseUrl"] ?? "https://api.groq.com/openai/v1").TrimEnd('/');
            string primaryModel = configuration["AiAssistant:Model"] ?? "openai/gpt-oss-120b";
            string fallbackModel = configuration["AiAssistant:FallbackModel"] ?? "llama-3.3-70b-versatile";
            string[] models = new[] { primaryModel, fallbackModel }
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            };

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(8);

            foreach (var model in models)
            {
                object payload = model.Contains("gpt-oss", StringComparison.OrdinalIgnoreCase)
                    ? new
                    {
                        model,
                        reasoning_effort = "low",
                        messages,
                        temperature = 0.1,
                        max_tokens = 1024
                    }
                    : new
                    {
                        model,
                        messages,
                        temperature = 0.1,
                        max_tokens = 512
                    };

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions")
                {
                    Content = JsonContent.Create(payload)
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                using var res = await client.SendAsync(request, ct);
                if (!res.IsSuccessStatusCode) continue;

                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
                if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    string? text = choices[0].GetProperty("message").GetProperty("content").GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                        return (text.Trim(), model);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("POS_AI_GROQ_FALLBACK: {Message}", ex.Message);
        }

        return (null, string.Empty);
    }

    private async Task<string?> TryCallGeminiJsonAsync(
        string apiKey, string systemPrompt, string userPrompt, CancellationToken ct)
    {
        try
        {
            string primaryModel = configuration["Gemini:Model"] ?? "gemini-flash-latest";
            string[] models = new[] { primaryModel, "gemini-flash-latest", "gemini-flash-lite-latest" }
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var payload = new
            {
                system_instruction = new { parts = new[] { new { text = systemPrompt } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = userPrompt } } } },
                generationConfig = new { temperature = 0.1, maxOutputTokens = 400 }
            };

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(6);

            foreach (var model in models)
            {
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = JsonContent.Create(payload)
                };
                request.Headers.Add("x-goog-api-key", apiKey);

                using var res = await client.SendAsync(request, ct);
                if (!res.IsSuccessStatusCode) continue;

                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
                if (doc.RootElement.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
                {
                    string? text = cands[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                        return text.Trim();
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("POS_AI_GEMINI_FALLBACK: {Message}", ex.Message);
        }

        return null;
    }

    private static bool TryParseIntentJson(string raw, out ParsedQuickOrderIntent? intent)
    {
        intent = null;
        try
        {
            int firstBrace = raw.IndexOf('{');
            int lastBrace = raw.LastIndexOf('}');
            if (firstBrace < 0 || lastBrace <= firstBrace)
                return false;

            string json = raw[firstBrace..(lastBrace + 1)];
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            int? showtimeId = root.TryGetProperty("showtimeId", out var stProp) && stProp.ValueKind == JsonValueKind.Number
                ? stProp.GetInt32()
                : null;
            int seatCount = root.TryGetProperty("seatCount", out var scProp) && scProp.ValueKind == JsonValueKind.Number
                ? scProp.GetInt32()
                : 2;
            string seatType = root.TryGetProperty("seatType", out var typeProp) && typeProp.ValueKind == JsonValueKind.String
                ? typeProp.GetString() ?? "Any"
                : "Any";
            string rowPref = root.TryGetProperty("rowPreference", out var rowProp) && rowProp.ValueKind == JsonValueKind.String
                ? rowProp.GetString() ?? "middle"
                : "middle";
            string? summary = root.TryGetProperty("summary", out var sumProp) && sumProp.ValueKind == JsonValueKind.String
                ? sumProp.GetString()
                : null;

            var products = new List<ParsedProductIntent>();
            if (root.TryGetProperty("products", out var prodProp) && prodProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in prodProp.EnumerateArray())
                {
                    if (item.TryGetProperty("productId", out var pid) && pid.ValueKind == JsonValueKind.Number)
                    {
                        int qty = item.TryGetProperty("quantity", out var qProp) && qProp.ValueKind == JsonValueKind.Number
                            ? qProp.GetInt32()
                            : 1;
                        products.Add(new ParsedProductIntent(pid.GetInt32(), Math.Max(1, qty)));
                    }
                }
            }

            intent = new ParsedQuickOrderIntent(showtimeId, Math.Clamp(seatCount, 1, 8), seatType, rowPref, products, summary);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // =========================================================================
    // DETERMINISTIC VIETNAMESE FALLBACK PARSER (Always Works Offline)
    // =========================================================================
    private static ParsedQuickOrderIntent ParseIntentDeterministically(
        string prompt,
        DateOnly todayLocal,
        DateOnly preferredDate,
        List<CandidateShowtime> candidates,
        List<PosConcessionProduct> products)
    {
        string lower = prompt.ToLowerInvariant();
        string norm = NormalizeSearch(prompt);

        int seatCount = 2;
        var countMatch = SeatCountRegex().Match(lower);
        if (countMatch.Success && int.TryParse(countMatch.Groups[1].Value, out int parsedCount))
            seatCount = Math.Clamp(parsedCount, 1, 8);

        string seatType = "Any";
        if (norm.Contains("sweetbox") || norm.Contains("ghe doi") || norm.Contains("cap doi"))
        {
            seatType = "Sweetbox";
            if (!lower.Contains("2 ghế đôi") && !lower.Contains("2 ghe doi") && seatCount == 2)
                seatCount = 1;
        }
        else if (norm.Contains("vip"))
        {
            seatType = "VIP";
        }
        else if (norm.Contains("thuong") || norm.Contains("standard"))
        {
            seatType = "Standard";
        }

        string rowPref = norm.Contains("hang dau") || norm.Contains("phia truoc") ? "front"
            : norm.Contains("hang cuoi") || norm.Contains("phia sau") ? "back"
            : "middle";

        var matchedShowtime = ResolveFallbackShowtime(prompt, todayLocal, preferredDate, candidates);

        var matchedProducts = new List<ParsedProductIntent>();
        foreach (var p in products)
        {
            string pNorm = NormalizeSearch(p.Name);
            if (norm.Contains(pNorm) ||
                (p.Category.Equals("Combo", StringComparison.OrdinalIgnoreCase) && norm.Contains("combo")) ||
                (p.Category.Equals("Popcorn", StringComparison.OrdinalIgnoreCase) && norm.Contains("bap")) ||
                (p.Category.Equals("Drink", StringComparison.OrdinalIgnoreCase) && (norm.Contains("nuoc") || norm.Contains("pepsi") || norm.Contains("coca"))))
            {
                matchedProducts.Add(new ParsedProductIntent(p.ProductId, 1));
                break;
            }
        }

        return new ParsedQuickOrderIntent(matchedShowtime?.ShowtimeId, seatCount, seatType, rowPref, matchedProducts, null);
    }

    private static CandidateShowtime? ResolveFallbackShowtime(
        string prompt,
        DateOnly todayLocal,
        DateOnly preferredDate,
        List<CandidateShowtime> candidates)
    {
        string norm = NormalizeSearch(prompt);
        DateOnly? targetDate = norm.Contains("ngay mai") || norm.Contains("toi mai") ? todayLocal.AddDays(1)
            : norm.Contains("hom nay") || norm.Contains("toi nay") ? todayLocal
            : preferredDate;

        int? targetHour = null;
        var hourMatch = HourHintRegex().Match(prompt);
        if (hourMatch.Success && int.TryParse(hourMatch.Groups[1].Value, out int h) && h is >= 0 and <= 23)
            targetHour = h;

        bool wantsEvening = norm.Contains("toi nay") || norm.Contains("buoi toi") || norm.Contains("toi ");
        bool wantsAfternoon = norm.Contains("chieu");
        bool wantsMorning = norm.Contains("sang");
        bool wants3D = norm.Contains("3d");
        bool wants2D = norm.Contains("2d");
        bool wantsKids = norm.Contains("tre em") || norm.Contains("hoat hinh") || norm.Contains("gia dinh");

        CandidateShowtime? best = null;
        int bestScore = int.MinValue;

        foreach (var c in candidates)
        {
            int score = 0;
            string titleNorm = NormalizeSearch(c.MovieTitle);
            string genreNorm = NormalizeSearch(c.Genre);

            if (norm.Contains(titleNorm))
                score += 100;
            else
            {
                var words = titleNorm.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3);
                score += words.Count(w => norm.Contains(w)) * 25;
            }

            if (wantsKids && (c.AgeRating is "P" or "K" || genreNorm.Contains("hoat hinh") || genreNorm.Contains("gia dinh")))
                score += 45;

            if (DateOnly.FromDateTime(c.StartsAtLocal.DateTime) == targetDate)
                score += 30;

            if (wants3D && c.FormatCode.Contains("3D", StringComparison.OrdinalIgnoreCase))
                score += 20;
            else if (wants2D && c.FormatCode.Contains("2D", StringComparison.OrdinalIgnoreCase))
                score += 15;

            int hour = c.StartsAtLocal.Hour;
            if (targetHour is { } th)
                score += Math.Max(0, 30 - Math.Abs(hour - th) * 10);
            else if (wantsEvening && hour >= 18)
                score += 20;
            else if (wantsAfternoon && hour is >= 12 and < 18)
                score += 20;
            else if (wantsMorning && hour < 12)
                score += 20;

            if (score > bestScore)
            {
                bestScore = score;
                best = c;
            }
        }

        return best;
    }

    private static string NormalizeSeatType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Any";
        string s = raw.Trim().ToLowerInvariant();
        if (s.Contains("vip")) return "VIP";
        if (s.Contains("sweet") || s.Contains("couple") || s.Contains("đôi") || s.Contains("doi")) return "Sweetbox";
        if (s.Contains("standard") || s.Contains("thường") || s.Contains("thuong")) return "Standard";
        return "Any";
    }

    private static string NormalizeRowPreference(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "middle";
        string s = raw.Trim().ToLowerInvariant();
        if (s is "front" or "back" or "middle") return s;
        return "middle";
    }

    private static string NormalizeSearch(string value)
    {
        string decomposed = value.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c == 'đ' || c == 'Đ' ? 'd' : char.ToLowerInvariant(c));
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
