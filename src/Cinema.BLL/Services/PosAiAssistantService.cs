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
    LoyaltyRewardOptions rewardOptions,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<PosAiAssistantService> logger)
{
    private const int MaxQuickOrderSeats = 8;
    private const int MaxPromptLength = 600;
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    [GeneratedRegex(@"(?<![\d.,-])(-?\d+(?:[.,]\d+)?)\s*(?:vé|ve|ghế|ghe|chỗ|cho|người|nguoi|cặp|cap|đôi|doi|ticket|tickets|seat|seats)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SeatCountRegex();

    [GeneratedRegex(@"(?<!\p{L})(một|mot|hai|ba|bốn|bon|tư|tu|năm|nam|sáu|sau|bảy|bay|tám|tam|chín|chin|mười|muoi)\s+(?:vé|ve|ghế|ghe|chỗ|cho|người|nguoi|cặp|cap)\b", RegexOptions.IgnoreCase)]
    private static partial Regex WordSeatCountRegex();

    // STRICT clock-time regex: NEVER matches "2 ghế", "2 ghe", "2 gói"!
    // Only matches: "19h", "19h30", "19g", "19g30", "19 giờ", "19 giờ 30", "19:30" (when h/g is NOT followed by a letter!)
    [GeneratedRegex(@"(?<![\d\p{L}])(\d{1,2})(?:\s*(?:giờ|gio|h(?!\p{L})|g(?!\p{L}))\s*(\d{2})?|:(\d{2}))(?![\d\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex HourHintRegex();

    [GeneratedRegex(@"\b(?:phim)\s+([a-z0-9\p{L}\s\-:]{2,40}?)(?=\s+(?:có|co|lúc|luc|suất|suat|tối|toi|chiều|chieu|sáng|sang|hôm|hom|ngày|ngay|mai|kia|hqua|ghế|ghe|hàng|hang|vé|ve|vip|thường|thuong|đôi|doi|sweetbox|2d|3d|\+|,|với|voi|và|va|à|doi thanh|đổi thành|không|khong|như|nhu|giá|gia)|\s*$)", RegexOptions.IgnoreCase)]
    private static partial Regex ExplicitMovieRegex();

    [GeneratedRegex(@"(?<![\p{L}\d])([A-Z])0?(\d{1,2})(?![\p{L}\d])", RegexOptions.IgnoreCase)]
    private static partial Regex SeatCodeRegex();

    [GeneratedRegex(@"\b(?:hàng|hang)\s+([A-Z])\b", RegexOptions.IgnoreCase)]
    private static partial Regex ExplicitRowRegex();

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
        string? Summary,
        string? ErrorMessage = null);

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

        if (prompt.Length > MaxPromptLength)
        {
            return new(false,
                $"Yêu cầu quá dài ({prompt.Length}/{MaxPromptLength} ký tự). Vui lòng nhập ngắn gọn hơn để tránh cắt mất thông tin.",
                "POS Validation");
        }

        DateTime nowUtc = DateTime.UtcNow;
        DateOnly todayLocal = DateOnly.FromDateTime(new DateTimeOffset(nowUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DateTime);

        // 0. Strict deterministic pre-validation (invalid hours, past dates/hours, negative/decimal/overflow/out-of-range seat counts)
        if (ValidateQuickOrderPrompt(prompt, todayLocal, nowUtc, out DateOnly? requestedDate, out (int Hour, int Minute)? requestedTime, out string? requestedSession) is { } validationError)
            return new(false, validationError, "POS Validation");

        if (request.PreferredDate is DateOnly pref && (pref < todayLocal.AddYears(-1) || pref > todayLocal.AddYears(1)))
        {
            return new(false,
                $"Ngày chiếu \"{pref:dd/MM/yyyy}\" nằm ngoài phạm vi hỗ trợ.",
                "POS Validation");
        }

        DateOnly baseDate = requestedDate ?? request.PreferredDate ?? todayLocal;
        DateOnly startDate = baseDate < todayLocal ? todayLocal : baseDate;
        DateOnly queryStart = requestedDate is DateOnly rdStart && rdStart > todayLocal ? rdStart : todayLocal;
        DateOnly endDate = requestedDate is DateOnly rdEnd ? rdEnd.AddDays(1) : (startDate > todayLocal.AddDays(30) ? startDate.AddDays(1) : startDate.AddDays(4));

        DateTime fromUtc = new DateTimeOffset(queryStart.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;
        DateTime untilUtc = new DateTimeOffset(endDate.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;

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

        // Guardrail 0A: Reject multi-movie orders in a single POS transaction (e.g. "2 vé phim Avatar và 2 vé phim Coco")
        string normFull = NormalizeSearch(prompt);
        string normForMulti = Regex.Replace(normFull, @"\b(?:ngay\s+\d{1,2}[/\-]\d{1,2}(?:[/\-]\d{4})?|ngay\s+mai|ngay\s+kia|hom\s+nay|hom\s+qua)\b", " ");
        var allMovieGroups = candidates.GroupBy(c => c.MovieId).Select(g => g.First().MovieTitle).ToList();
        var exactTitleMatches = allMovieGroups
            .Where(t => normForMulti.Contains(NormalizeSearch(t), StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (exactTitleMatches.Count == 1)
        {
            // Remove the exact matched full title (e.g. "jumanji: the gioi dao chieu") so shared subtitle words ("the gioi") don't falsely match another movie!
            normForMulti = normForMulti.Replace(NormalizeSearch(exactTitleMatches[0]), " ", StringComparison.OrdinalIgnoreCase);
        }
        var distinctMentionedMovies = exactTitleMatches.Count == 1
            ? exactTitleMatches.Concat(allMovieGroups
                .Where(t => !t.Equals(exactTitleMatches[0], StringComparison.OrdinalIgnoreCase) &&
                            SignificantTitleWords(NormalizeSearch(t)).Any(w => Regex.IsMatch(normForMulti, $@"\b{Regex.Escape(w)}\b"))))
                .Distinct()
                .ToList()
            : allMovieGroups
                .Where(t => SignificantTitleWords(NormalizeSearch(t)).Any(w => Regex.IsMatch(normForMulti, $@"\b{Regex.Escape(w)}\b")))
                .ToList();
        if (distinctMentionedMovies.Count >= 2)
        {
            return new(false,
                $"Mỗi hóa đơn POS chỉ áp dụng cho 1 suất chiếu duy nhất (bạn đang yêu cầu nhiều phim: {string.Join(", ", distinctMentionedMovies)}). Vui lòng tách thành từng đơn riêng.",
                "POS Validation");
        }

        // Enforce strict date filter when user explicitly specified a date ("hôm nay", "sáng mai", "ngày kia", "04/01", "05/01/2027")
        var scopedCandidates = requestedDate is DateOnly reqDay
            ? candidates.Where(c => DateOnly.FromDateTime(c.StartsAtLocal.DateTime) == reqDay).ToList()
            : candidates;

        if (scopedCandidates.Count == 0 && requestedDate is DateOnly emptyDay)
        {
            return new(false,
                $"Hiện không có suất chiếu nào đang mở bán vào ngày {emptyDay:dd/MM/yyyy}.",
                "POS Validation");
        }

        // Enforce strict format filter when user explicitly requested 2D or 3D
        string? requestedFormat = Regex.IsMatch(normFull, @"\b3d\b") ? "3D"
            : Regex.IsMatch(normFull, @"\b2d\b") ? "2D"
            : null;

        // Guardrail 0B: If prompt is too vague (no movie name, no genre, no explicit time) -> clarify instead of guessing!
        if (IsAmbiguousMoviePrompt(prompt, scopedCandidates))
        {
            string availableMovies = string.Join(", ", scopedCandidates.Select(c => c.MovieTitle).Distinct().Take(6));
            return new(false,
                $"Bạn muốn đặt phim nào? Hiện đang mở bán: {availableMovies}. Hãy nêu thêm tên phim hoặc khung giờ (VD: \"2 ghế VIP phim Avengers tối nay\").",
                "POS Clarification");
        }

        // 1. Resolve target movie candidates FIRST, then apply JOINT constraints (Movie ∩ Date ∩ Format ∩ ExactTime/Session)!
        var (intent, poweredBy) = await ParseIntentWithAiAsync(prompt, todayLocal, baseDate, scopedCandidates, products, ct);
        intent ??= ParseIntentDeterministically(prompt, todayLocal, baseDate, scopedCandidates, products);

        if (!string.IsNullOrWhiteSpace(intent.ErrorMessage))
        {
            // Verify LLM errorMessage against real SQL candidates before rejecting (guards against LLM false negatives!)
            if (ResolveFallbackShowtime(prompt, todayLocal, baseDate, scopedCandidates, out _) is null)
                return new(false, intent.ErrorMessage, poweredBy);
        }

        int? explicitSeatCount = ExtractFinalRequestedSeatCount(prompt, out _);
        int requestedSeats = explicitSeatCount ?? intent.SeatCount;
        if (requestedSeats <= 0 || requestedSeats > MaxQuickOrderSeats)
        {
            return new(false,
                $"Mỗi lượt AI Bán vé nhanh chỉ hỗ trợ từ 1 đến {MaxQuickOrderSeats} ghế liền kề (bạn đang yêu cầu {requestedSeats} ghế). Với đoàn trên {MaxQuickOrderSeats} khách, vui lòng chọn thủ công hoặc tách đơn.",
                poweredBy);
        }

        // Resolve target movieId from prompt or LLM intent
        CandidateShowtime? movieSeed = intent.ShowtimeId is { } id
            ? scopedCandidates.FirstOrDefault(c => c.ShowtimeId == id)
            : null;

        if (movieSeed is not null && !MatchesExplicitMovieIfAny(prompt, movieSeed, scopedCandidates, out _))
            movieSeed = null;

        string? missingMovie = null;
        movieSeed ??= ResolveFallbackShowtime(prompt, todayLocal, baseDate, scopedCandidates, out missingMovie);
        if (movieSeed is null)
        {
            string availableMovies = string.Join(", ", scopedCandidates.Select(c => c.MovieTitle).Distinct().Take(6));
            string msg = !string.IsNullOrWhiteSpace(missingMovie)
                ? $"Hiện không có suất chiếu đang mở bán cho phim \"{missingMovie}\". Phim đang mở bán: {availableMovies}."
                : $"Không tìm thấy suất chiếu phù hợp. Phim đang mở bán: {availableMovies}.";
            return new(false, msg, poweredBy);
        }

        // Apply JOINT constraints simultaneously on all showtimes of this resolved movie (Date already scoped!)
        var movieSlots = scopedCandidates.Where(c => c.MovieId == movieSeed.MovieId).ToList();
        var jointMatches = movieSlots.AsEnumerable();

        if (requestedFormat is not null)
            jointMatches = jointMatches.Where(c => c.FormatCode.Equals(requestedFormat, StringComparison.OrdinalIgnoreCase));

        if (requestedTime is { Hour: int reqH, Minute: int reqM })
        {
            bool approxTime = Regex.IsMatch(normFull, @"\b(khoang|tam|gan|xap xi|around)\b");
            int toleranceMins = approxTime ? 15 : 0;
            int targetMins = reqH * 60 + reqM;
            jointMatches = jointMatches.Where(c => Math.Abs((c.StartsAtLocal.Hour * 60 + c.StartsAtLocal.Minute) - targetMins) <= toleranceMins);
        }
        else if (requestedSession is not null)
        {
            jointMatches = requestedSession switch
            {
                "morning" => jointMatches.Where(c => c.StartsAtLocal.Hour < 12),
                "afternoon" => jointMatches.Where(c => c.StartsAtLocal.Hour is >= 12 and < 18),
                "evening" => jointMatches.Where(c => c.StartsAtLocal.Hour >= 18),
                _ => jointMatches
            };
        }

        var matchedList = jointMatches.OrderBy(c => c.StartsAtLocal).ToList();
        if (matchedList.Count == 0)
        {
            var condParts = new List<string>();
            if (requestedFormat is not null) condParts.Add(requestedFormat);
            if (requestedTime is { Hour: int rh, Minute: int rm }) condParts.Add($"{rh:00}:{rm:00}");
            else if (requestedSession is not null) condParts.Add(requestedSession == "morning" ? "buổi sáng" : requestedSession == "afternoon" ? "buổi chiều" : "buổi tối");
            if (requestedDate is DateOnly rd) condParts.Add($"ngày {rd:dd/MM/yyyy}");

            string slotList = string.Join(", ", movieSlots.Select(s => $"{s.StartsAtLocal:HH:mm dd/MM} ({s.FormatCode} · {s.AuditoriumName})").Take(6));
            return new(false,
                $"Phim {movieSeed.MovieTitle} không có suất khớp đồng thời [{string.Join(" · ", condParts)}]. Các suất đang mở bán: {slotList}.",
                "POS Validation");
        }

        CandidateShowtime chosenShowtime = matchedList.FirstOrDefault(c => c.ShowtimeId == movieSeed.ShowtimeId) ?? matchedList[0];

        // 3. Load live seat map & apply Explicit Seat Codes / Excluded Seat Codes / Row Letter / Smart Picker
        var seatMap = await showtimeService.GetSeatMapAsync(chosenShowtime.ShowtimeId, ct);
        if (seatMap is null)
        {
            return new(false,
                $"Suất chiếu {chosenShowtime.MovieTitle} ({chosenShowtime.StartsAtLocal:HH:mm}) vừa đóng bán. Vui lòng thử suất khác.",
                poweredBy);
        }

        int desiredSeats = requestedSeats;
        string seatType = NormalizeSeatType(intent.SeatType);
        if (seatType == "Sweetbox" && explicitSeatCount == 2 &&
            !normFull.Contains("2 ghe doi") && !normFull.Contains("2 sweetbox"))
        {
            desiredSeats = 1;
        }
        string rowPref = NormalizeRowPreference(intent.RowPreference);

        ExtractSeatConstraints(prompt, out var requestedSeatCodes, out var duplicateSeatCodes, out var excludedSeatCodes, out char? explicitRowLetter);
        List<PosShowtimeSeat> pickedSeats;
        bool usedFallbackType = false;

        if (duplicateSeatCodes.Count > 0)
        {
            return new(false,
                $"Mã ghế {string.Join(", ", duplicateSeatCodes)} bị nhập trùng. Vui lòng kiểm tra lại danh sách ghế.",
                "POS Validation");
        }

        if (requestedSeatCodes.Count > 0)
        {
            if (explicitSeatCount is int reqCnt && reqCnt != requestedSeatCodes.Count)
            {
                return new(false,
                    $"Bạn yêu cầu {reqCnt} vé nhưng đã chỉ định {requestedSeatCodes.Count} ghế ({string.Join(", ", requestedSeatCodes)}). Bạn muốn giữ {reqCnt} vé hay đổi thành {requestedSeatCodes.Count} ghế?",
                    "POS Clarification");
            }

            pickedSeats = [];
            var missingOrBusy = new List<string>();
            foreach (string normCode in requestedSeatCodes)
            {
                var found = seatMap.Seats.FirstOrDefault(s => NormalizeSeatCode(s.Code) == normCode);
                if (found is null || found.Availability != PosSeatAvailability.Available || !found.Price.HasValue)
                    missingOrBusy.Add(normCode);
                else if (pickedSeats.All(p => p.SeatId != found.SeatId))
                    pickedSeats.Add(found);
            }
            if (missingOrBusy.Count > 0)
            {
                return new(false,
                    $"Ghế {string.Join(", ", missingOrBusy)} không tồn tại hoặc không còn trống trong phòng {chosenShowtime.AuditoriumName}.",
                    "POS Validation");
            }

            if (seatType != "Any")
            {
                var wrongTypes = pickedSeats
                    .Where(s => !string.Equals(s.SeatType, seatType, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (wrongTypes.Count > 0)
                {
                    return new(false,
                        $"Mâu thuẫn loại ghế: bạn yêu cầu ghế {seatType} nhưng {string.Join(", ", wrongTypes.Select(s => $"{s.Code} là ghế {s.SeatType}"))}. Bạn muốn đổi sang ghế {seatType} hay giữ {string.Join(", ", pickedSeats.Select(s => s.Code))}?",
                        "POS Clarification");
                }
            }

            if (PosSeatSelectionRules.FindGaps(seatMap.Seats, pickedSeats.Select(s => s.SeatId).ToHashSet()).Count > 0)
            {
                return new(false,
                    $"Các ghế chỉ định ({string.Join(", ", pickedSeats.Select(s => s.Code))}) bị chừa ghế trống ở giữa, không hợp lệ theo quy định rạp.",
                    "POS Validation");
            }
        }
        else
        {
            var excludedIds = seatMap.Seats
                .Where(s => excludedSeatCodes.Contains(NormalizeSeatCode(s.Code)))
                .Select(s => s.SeatId)
                .ToHashSet();
            (pickedSeats, usedFallbackType) = PickBestContiguousSeats(seatMap, desiredSeats, seatType, rowPref, excludedIds, explicitRowLetter);
        }

        if (pickedSeats.Count == 0)
        {
            return new(false,
                $"Suất {chosenShowtime.MovieTitle} ({chosenShowtime.StartsAtLocal:HH:mm dd/MM}) không đủ {desiredSeats} ghế trống liền kề hợp lệ theo yêu cầu.",
                poweredBy);
        }

        // 4. Resolve suggested concession products (respecting negated combo like "không cần combo"!)
        bool negatedConcession = Regex.IsMatch(normFull, @"\b(khong can|khong lay|khoi|khong mua|bo)\s+(combo|cb|bap|nuoc|snack)\b");
        var productMap = products.ToDictionary(p => p.ProductId);
        var suggestedProducts = new List<PosAiQuickOrderProductDto>();
        if (!negatedConcession)
        {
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
        }

        decimal ticketTotal = pickedSeats.Sum(s => s.Price.GetValueOrDefault());
        decimal productTotal = suggestedProducts.Sum(p => p.UnitPrice * p.Quantity);
        string[] seatCodes = pickedSeats.Select(s => s.Code).ToArray();
        int[] seatIds = pickedSeats.Select(s => s.SeatId).ToArray();

        string seatListText = string.Join(", ", seatCodes);
        string typeNote = usedFallbackType && seatType != "Any"
            ? $" (không đủ ghế {seatType} liền kề nên tự chọn ghế trống đẹp nhất)"
            : string.Empty;
        bool askedForConcession = !negatedConcession && Regex.IsMatch(normFull, @"\b(combo|cb|bap|nuoc|snack|pepsi|coca)\b");
        string productNote = suggestedProducts.Count > 0
            ? $" · Sẽ tự thêm ở bước Bắp nước: {string.Join(", ", suggestedProducts.Select(p => $"{p.Quantity}x {p.Name}"))}."
            : askedForConcession
                ? " · Lưu ý: hiện không có món bắp nước/combo phù hợp còn hàng trong kho."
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
        string rowPreference,
        HashSet<int>? excludedSeatIds = null,
        char? explicitRowLetter = null)
    {
        if (preferredSeatType != "Any")
        {
            var typed = FindBestBlock(map, desiredCount, preferredSeatType, rowPreference, excludedSeatIds, explicitRowLetter);
            if (typed.Count > 0)
                return (typed, false);
        }

        var any = FindBestBlock(map, desiredCount, "Any", rowPreference, excludedSeatIds, explicitRowLetter);
        return (any, preferredSeatType != "Any");
    }

    private static List<PosShowtimeSeat> FindBestBlock(
        PosShowtimeSeatMap map,
        int count,
        string seatTypeFilter,
        string rowPreference,
        HashSet<int>? excludedSeatIds = null,
        char? explicitRowLetter = null)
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
            if (explicitRowLetter is char rl && !rowSeats[0].Code.StartsWith(rl.ToString(), StringComparison.OrdinalIgnoreCase))
                continue;

            for (int start = 0; start <= rowSeats.Count - count; start++)
            {
                var block = new List<PosShowtimeSeat>(count);
                bool valid = true;

                for (int i = 0; i < count; i++)
                {
                    var seat = rowSeats[start + i];
                    if (seat.Availability != PosSeatAvailability.Available || !seat.Price.HasValue ||
                        (excludedSeatIds is not null && excludedSeatIds.Contains(seat.SeatId)))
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
          "summary": "Tóm tắt ngắn",
          "errorMessage": null
        }
        """);
        sb.AppendLine("Quy tắc BẮT BUỘC:");
        sb.AppendLine("- Chọn showtimeId CHÍNH XÁC từ danh sách bên dưới khớp nhất với tên phim/thể loại/độ tuổi/khung giờ/định dạng (2D/3D) và ngày yêu cầu.");
        sb.AppendLine("- NẾU khách nêu tên 1 bộ phim KHÔNG CÓ trong danh sách suất chiếu mở bán (VD: Coco, Doraemon, Zzzxxx999 khi danh sách không có) -> BẮT BUỘC trả showtimeId: null và ghi rõ errorMessage tiếng Việt. TUYỆT ĐỐI KHÔNG tự thay thế bằng phim khác!");
        sb.AppendLine("- NẾU khách tự sửa yêu cầu trong câu (VD: '2 vé phim Avengers, à đổi thành 4 vé') -> lấy số lượng CUỐI CÙNG (4).");
        sb.AppendLine("- Hiểu tiếng Việt không dấu và viết tắt: '2ve' = 2 vé, '1cb' = 1 combo, 'bap' = bắp, 'nuoc' = nước.");
        sb.AppendLine("- Nếu khách yêu cầu > 8 ghế hoặc <= 0 ghế -> trả nguyên số đó trong seatCount (KHÔNG tự sửa thành 2 hay 8) và có thể điền errorMessage.");
        sb.AppendLine("- Nếu khách nói 'tối nay' -> ưu tiên suất từ 18:00 trở đi hôm nay; 'chiều' -> 13:00-17:59; 'sáng' -> trước 12:00; 'ngày mai' -> ngày hôm sau.");
        sb.AppendLine("- Nếu khách chọn ghế đôi/Sweetbox cho 2 người hoặc '1 ghế đôi' -> seatType=\"Sweetbox\", seatCount=1 (mỗi ghế Sweetbox ngồi 2 người). Nếu nói '2 ghế đôi' -> seatCount=2.");
        sb.AppendLine("- Nếu không nhắc loại ghế -> seatType=\"Any\". Nếu không nhắc số ghế -> seatCount=2.");
        sb.AppendLine("- Chỉ thêm products nếu yêu cầu có nhắc bắp/nước/combo/cb/snack, dùng đúng productId trong danh sách.");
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
            string? errorMessage = root.TryGetProperty("errorMessage", out var errProp) && errProp.ValueKind == JsonValueKind.String
                ? errProp.GetString()
                : null;

            // Reject empty/uninformative JSON like "{}" so deterministic fallback handles it cleanly
            if (showtimeId is null && string.IsNullOrWhiteSpace(errorMessage))
                return false;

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

            intent = new ParsedQuickOrderIntent(showtimeId, seatCount, seatType, rowPref, products, summary, errorMessage);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // =========================================================================
    // STRICT PRE-VALIDATION & DETERMINISTIC FALLBACK PARSER
    // =========================================================================
    private static string NormalizeSeatCode(string code)
    {
        var m = SeatCodeRegex().Match(code.Trim());
        return m.Success
            ? $"{char.ToUpperInvariant(m.Groups[1].Value[0])}{int.Parse(m.Groups[2].Value):00}"
            : code.Trim().ToUpperInvariant();
    }

    private static void ExtractSeatConstraints(
        string prompt,
        out List<string> requestedCodes,
        out List<string> duplicateCodes,
        out HashSet<string> excludedCodes,
        out char? explicitRowLetter)
    {
        requestedCodes = [];
        duplicateCodes = [];
        excludedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        explicitRowLetter = null;

        var rowM = ExplicitRowRegex().Match(prompt);
        if (rowM.Success)
            explicitRowLetter = char.ToUpperInvariant(rowM.Groups[1].Value[0]);

        string norm = NormalizeSearch(prompt);
        // Detect excluded seats after "không lấy", "không chọn", "trừ", "bỏ", "né"
        foreach (Match exM in Regex.Matches(norm, @"\b(?:khong lay|khong chon|tru|bo|ne)\s+(?:ghe\s+)?([a-z]0?\d{1,2}(?:[\s,vàva]+[a-z]0?\d{1,2})*)\b", RegexOptions.IgnoreCase))
        {
            foreach (Match sc in SeatCodeRegex().Matches(exM.Groups[1].Value))
                excludedCodes.Add(NormalizeSeatCode(sc.Value));
        }

        // Remaining explicit seat codes (ignore "2D", "3D", "C13", "C16", "C18", "T13", "T16", "T18")
        foreach (Match sc in SeatCodeRegex().Matches(prompt))
        {
            string upper = sc.Value.ToUpperInvariant();
            if (upper is "C13" or "C16" or "C18" or "T13" or "T16" or "T18")
                continue;
            string normCode = NormalizeSeatCode(upper);
            if (excludedCodes.Contains(normCode))
                continue;
            if (requestedCodes.Contains(normCode))
            {
                if (!duplicateCodes.Contains(normCode))
                    duplicateCodes.Add(normCode);
            }
            else
            {
                requestedCodes.Add(normCode);
            }
        }
    }

    private static string? ValidateQuickOrderPrompt(
        string prompt,
        DateOnly todayLocal,
        DateTime nowUtc,
        out DateOnly? requestedDate,
        out (int Hour, int Minute)? requestedTime,
        out string? requestedSession)
    {
        requestedDate = null;
        requestedTime = null;
        requestedSession = null;
        string norm = NormalizeSearch(prompt);
        var nowLocal = new DateTimeOffset(nowUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);

        // 1. Reject negative, decimal, overflow, or written > 8 seat counts (e.g. "-2 vé", "1.5 vé", "chín vé", "mười vé")
        var seatMatches = SeatCountRegex().Matches(prompt);
        if (seatMatches.Count > 0)
        {
            string rawNum = seatMatches[^1].Groups[1].Value;
            if (rawNum.StartsWith('-'))
                return $"Số lượng vé \"{rawNum}\" không hợp lệ (không thể là số âm). Vui lòng nhập từ 1 đến {MaxQuickOrderSeats} ghế.";
            if (rawNum.Contains('.') || rawNum.Contains(','))
                return $"Số lượng vé \"{rawNum}\" phải là số nguyên (từ 1 đến {MaxQuickOrderSeats} ghế).";
            if (!int.TryParse(rawNum, out int parsedCount))
                return $"Số lượng vé \"{rawNum}\" vượt quá giới hạn cho phép (tối đa {MaxQuickOrderSeats} ghế liền kề).";
            if (parsedCount <= 0 || parsedCount > MaxQuickOrderSeats)
                return $"Mỗi lượt AI Bán vé nhanh chỉ hỗ trợ từ 1 đến {MaxQuickOrderSeats} ghế liền kề (bạn đang yêu cầu {parsedCount} ghế). Với đoàn trên {MaxQuickOrderSeats} khách, vui lòng chọn thủ công hoặc tách đơn.";
        }
        else if (ExtractFinalRequestedSeatCount(prompt, out _) is int wordCount && (wordCount <= 0 || wordCount > MaxQuickOrderSeats))
        {
            return $"Mỗi lượt AI Bán vé nhanh chỉ hỗ trợ từ 1 đến {MaxQuickOrderSeats} ghế liền kề (bạn đang yêu cầu {wordCount} ghế). Với đoàn trên {MaxQuickOrderSeats} khách, vui lòng chọn thủ công hoặc tách đơn.";
        }

        // 2. Reject past date references & detect explicit target date (including "ngày kia", "dd/MM", "dd/MM/yyyy")
        if (Regex.IsMatch(norm, @"\b(hom qua|hqua|hom kia|tuan truoc|thang truoc|yesterday)\b"))
            return "Không thể đặt vé cho thời gian trong quá khứ (hôm qua). Vui lòng chọn suất chiếu từ hôm nay trở đi.";

        foreach (Match dm in Regex.Matches(prompt, @"\b(\d{1,2})[/\-](\d{1,2})[/\-](\d{4})\b"))
        {
            if (int.TryParse(dm.Groups[1].Value, out int d) &&
                int.TryParse(dm.Groups[2].Value, out int m) &&
                int.TryParse(dm.Groups[3].Value, out int y))
            {
                if (!DateOnly.TryParse($"{y:0000}-{m:00}-{d:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                    return $"Ngày chiếu \"{dm.Value}\" không hợp lệ. Vui lòng kiểm tra lại.";
                if (parsedDate < todayLocal)
                    return $"Không thể đặt vé cho ngày trong quá khứ ({parsedDate:dd/MM/yyyy}). Vui lòng chọn từ hôm nay ({todayLocal:dd/MM/yyyy}) trở đi.";
                if (parsedDate > todayLocal.AddDays(90))
                    return $"Ngày chiếu {parsedDate:dd/MM/yyyy} vượt quá lịch mở bán hiện tại.";
                requestedDate = parsedDate;
            }
        }

        // Short date dd/MM without year (e.g. "ngày 04/01")
        if (requestedDate is null)
        {
            foreach (Match sm in Regex.Matches(prompt, @"(?<!\d)(\d{1,2})/(\d{1,2})(?![/\d])"))
            {
                if (int.TryParse(sm.Groups[1].Value, out int d) &&
                    int.TryParse(sm.Groups[2].Value, out int m))
                {
                    int year = todayLocal.Year;
                    if (todayLocal.Month == 12 && m == 1) year++;
                    if (!DateOnly.TryParse($"{year:0000}-{m:00}-{d:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                        return $"Ngày chiếu \"{sm.Value}\" không hợp lệ. Vui lòng kiểm tra lại.";
                    if (parsedDate < todayLocal)
                        return $"Không thể đặt vé cho ngày trong quá khứ ({parsedDate:dd/MM/yyyy}). Vui lòng chọn từ hôm nay ({todayLocal:dd/MM/yyyy}) trở đi.";
                    requestedDate = parsedDate;
                }
            }
        }

        bool asksDayAfterTomorrow = Regex.IsMatch(norm, @"\b(ngay kia|ngay mot)\b");
        bool asksTomorrow = !asksDayAfterTomorrow && Regex.IsMatch(norm, @"\b(ngay mai|sang mai|chieu mai|toi mai|tomorrow|mai)\b");
        bool asksToday = Regex.IsMatch(norm, @"\b(hom nay|toi nay|chieu nay|sang nay|today|tonight)\b");
        if (requestedDate is null)
        {
            if (asksDayAfterTomorrow) requestedDate = todayLocal.AddDays(2);
            else if (asksTomorrow) requestedDate = todayLocal.AddDays(1);
            else if (asksToday) requestedDate = todayLocal;
        }

        // Detect session (morning / afternoon / evening)
        if (Regex.IsMatch(norm, @"\b(sang|buoi sang|sang nay|sang mai)\b")) requestedSession = "morning";
        else if (Regex.IsMatch(norm, @"\b(chieu|buoi chieu|chieu nay|chieu mai)\b")) requestedSession = "afternoon";
        else if (Regex.IsMatch(norm, @"\b(toi|buoi toi|toi nay|toi mai|tonight)\b")) requestedSession = "evening";

        // 3. Reject invalid clock hours (e.g., 25h, 99h, 19:75) and past hours ONLY when booking for today
        bool isToday = !asksTomorrow && !asksDayAfterTomorrow && (requestedDate is null || requestedDate == todayLocal);
        foreach (Match hm in HourHintRegex().Matches(prompt))
        {
            if (int.TryParse(hm.Groups[1].Value, out int h))
            {
                int min = hm.Groups[2].Success && int.TryParse(hm.Groups[2].Value, out int mv1) ? mv1
                    : hm.Groups[3].Success && int.TryParse(hm.Groups[3].Value, out int mv2) ? mv2 : 0;
                if (h > 23 || min > 59)
                    return $"Giờ chiếu \"{hm.Value}\" không hợp lệ. Vui lòng nhập khung giờ từ 00:00 đến 23:59.";
                requestedTime = (h, min);
                if (isToday && (h < nowLocal.Hour || (h == nowLocal.Hour && min < nowLocal.Minute)))
                {
                    return $"Khung giờ {h:00}:{min:00} hôm nay đã qua (hiện tại là {nowLocal:HH:mm}). Vui lòng chọn suất chiếu muộn hơn hoặc ngày mai.";
                }
            }
        }

        return null;
    }

    private static bool IsAmbiguousMoviePrompt(string prompt, List<CandidateShowtime> candidates)
    {
        if (candidates.Select(c => c.MovieId).Distinct().Count() <= 1)
            return false;

        string norm = NormalizeSearch(prompt);
        if (norm.Contains("gan nhat") || norm.Contains("som nhat") || norm.Contains("bat ky") ||
            norm.Contains("hoat hinh") || norm.Contains("tre em") || norm.Contains("gia dinh") ||
            norm.Contains("hanh dong") || norm.Contains("kinh di") || norm.Contains("tinh cam") ||
            norm.Contains("phieu luu") || norm.Contains("gia tuong") ||
            ExplicitMovieRegex().IsMatch(prompt))
        {
            return false;
        }

        bool mentionsAnyMovie = candidates.Any(c =>
            SignificantTitleWords(NormalizeSearch(c.MovieTitle))
                .Any(w => Regex.IsMatch(norm, $@"\b{Regex.Escape(w)}\b")));
        if (mentionsAnyMovie)
            return false;

        string stripped = norm;
        stripped = Regex.Replace(stripped, @"\b\d+\s*(?:ve|ghe|cho|nguoi|cap|doi|cb|combo|bap|nuoc|h|g)\b", " ");
        stripped = Regex.Replace(stripped, @"\b\d{1,2}\s*[:hg]\s*\d{0,2}\b", " ");
        stripped = Regex.Replace(stripped, @"\b(dat|cho|lay|mua|xem|suat|toi|chieu|sang|nay|mai|hom|ngay|vip|thuong|standard|sweetbox|ghe|doi|ve|combo|cb|bap|nuoc|snack|goi|hang|dau|giua|cuoi|lien|nhau|canh|2d|3d|voi|va|them|khong|co|phim|mot|hai|ba|bon|tu|nam|sau|bay|tam)\b", " ");
        stripped = Regex.Replace(stripped, @"[^a-z0-9\s]", " ");
        bool hasUnknownMovieToken = stripped.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(t => t.Length >= 3 && !t.All(char.IsDigit));
        if (hasUnknownMovieToken)
            return false;

        return true;
    }

    private static int? ExtractFinalRequestedSeatCount(string prompt, out bool overflow)
    {
        overflow = false;
        var matches = SeatCountRegex().Matches(prompt);
        if (matches.Count > 0)
        {
            string raw = matches[^1].Groups[1].Value;
            if (int.TryParse(raw, out int val))
                return val;
            overflow = true;
            return null;
        }

        var wordMatches = WordSeatCountRegex().Matches(prompt);
        if (wordMatches.Count > 0)
        {
            return NormalizeSearch(wordMatches[^1].Groups[1].Value) switch
            {
                "mot" => 1, "hai" => 2, "ba" => 3, "bon" or "tu" => 4,
                "nam" => 5, "sau" => 6, "bay" => 7, "tam" => 8,
                "chin" => 9, "muoi" => 10,
                _ => null
            };
        }

        return null;
    }

    private static readonly HashSet<string> TitleStopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "phim", "movie", "the", "and", "cho", "cua", "voi", "mot", "hai", "phan", "tap"
    };

    private static string[] SignificantTitleWords(string titleNorm) =>
        titleNorm.Split([' ', ':', '-', '·', ','], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3 && !TitleStopWords.Contains(w) && !w.All(char.IsDigit))
            .ToArray();

    private static bool MatchesExplicitMovieIfAny(
        string prompt,
        CandidateShowtime chosen,
        List<CandidateShowtime> allCandidates,
        out string? requestedMovie)
    {
        requestedMovie = null;
        string normPrompt = NormalizeSearch(prompt);
        string chosenTitleNorm = NormalizeSearch(chosen.MovieTitle);
        string chosenGenreNorm = NormalizeSearch(chosen.Genre);

        // If the prompt already contains a significant token of the chosen title (excluding stop words like "phim"), it's a valid match
        var chosenWords = SignificantTitleWords(chosenTitleNorm);
        if (chosenWords.Any(w => Regex.IsMatch(normPrompt, $@"\b{Regex.Escape(w)}\b")))
            return true;

        // Check if user explicitly wrote "phim <something>"
        var m = ExplicitMovieRegex().Match(prompt);
        if (m.Success)
        {
            string rawMovie = m.Groups[1].Value.Trim();
            string normMovie = NormalizeSearch(rawMovie);
            string[] genericGenres = ["hoat hinh", "tre em", "gia dinh", "hanh dong", "kinh di", "tinh cam", "hai", "phieu luu", "gia tuong", "vien tuong", "moi", "hay", "hot", "bat ky", "nao"];
            if (genericGenres.Any(g => normMovie.Contains(g)))
            {
                if (normMovie.Contains("tre em") || normMovie.Contains("hoat hinh") || normMovie.Contains("gia dinh"))
                    return chosen.AgeRating is "P" or "K" || chosenGenreNorm.Contains("hoat hinh") || chosenGenreNorm.Contains("gia dinh");
                return true;
            }

            // Explicit movie name was given — must match chosen movie title!
            var reqWords = normMovie.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 2).ToArray();
            if (reqWords.Length > 0 && !reqWords.Any(w => chosenTitleNorm.Contains(w)))
            {
                requestedMovie = rawMovie;
                return false;
            }
        }

        // Also catch shorthand without the word "phim", e.g., "2ve vip coco 19h + 1cb"
        string stripped = normPrompt;
        stripped = Regex.Replace(stripped, @"\b\d+\s*(?:ve|ghe|cho|nguoi|cap|doi|cb|combo|bap|nuoc|h|g)\b", " ");
        stripped = Regex.Replace(stripped, @"\b\d{1,2}\s*[:hg]\s*\d{0,2}\b", " ");
        stripped = Regex.Replace(stripped, @"\b(dat|cho|lay|mua|xem|suat|toi|chieu|sang|nay|mai|hom|ngay|vip|thuong|standard|sweetbox|ghe|doi|ve|combo|cb|bap|nuoc|snack|hang|dau|giua|cuoi|lien|nhau|canh|2d|3d|voi|va|them|khong|co|gan|nhat|a|doi|thanh|sua|thoi|phim|hoat|hinh|tre|em|gia|dinh|hanh|dong|kinh|di|tinh|cam|hai|phieu|luu|tuong)\b", " ");
        stripped = Regex.Replace(stripped, @"[^a-z0-9\s]", " ");
        var leftoverTokens = stripped.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length >= 3 && !t.All(char.IsDigit)).ToArray();

        if (leftoverTokens.Length > 0 && !leftoverTokens.Any(t => chosenTitleNorm.Contains(t) || chosenGenreNorm.Contains(t)))
        {
            // Check if leftover tokens match NONE of the available movies -> user asked for a non-existent movie like "coco"
            bool matchesAnyAvailable = allCandidates.Any(c =>
            {
                string ct = NormalizeSearch(c.MovieTitle);
                return leftoverTokens.Any(t => ct.Contains(t));
            });
            if (!matchesAnyAvailable)
            {
                requestedMovie = string.Join(" ", leftoverTokens);
                return false;
            }
        }

        return true;
    }

    private static ParsedQuickOrderIntent ParseIntentDeterministically(
        string prompt,
        DateOnly todayLocal,
        DateOnly preferredDate,
        List<CandidateShowtime> candidates,
        List<PosConcessionProduct> products)
    {
        string lower = prompt.ToLowerInvariant();
        string norm = NormalizeSearch(prompt);

        int seatCount = ExtractFinalRequestedSeatCount(prompt, out _) ?? 2;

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

        var matchedShowtime = ResolveFallbackShowtime(prompt, todayLocal, preferredDate, candidates, out string? missingMovie);

        var matchedProducts = new List<ParsedProductIntent>();
        bool wantsCombo = norm.Contains("combo") || Regex.IsMatch(norm, @"\b\d*\s*cb\b");
        foreach (var p in products)
        {
            string pNorm = NormalizeSearch(p.Name);
            if (norm.Contains(pNorm) ||
                (p.Category.Equals("Combo", StringComparison.OrdinalIgnoreCase) && wantsCombo) ||
                (p.Category.Equals("Popcorn", StringComparison.OrdinalIgnoreCase) && norm.Contains("bap")) ||
                (p.Category.Equals("Drink", StringComparison.OrdinalIgnoreCase) && (norm.Contains("nuoc") || norm.Contains("pepsi") || norm.Contains("coca"))))
            {
                matchedProducts.Add(new ParsedProductIntent(p.ProductId, 1));
                break;
            }
        }

        string? err = matchedShowtime is null && !string.IsNullOrWhiteSpace(missingMovie)
            ? $"Hiện không có suất chiếu đang mở bán cho phim \"{missingMovie}\"."
            : null;

        return new ParsedQuickOrderIntent(matchedShowtime?.ShowtimeId, seatCount, seatType, rowPref, matchedProducts, null, err);
    }

    private static CandidateShowtime? ResolveFallbackShowtime(
        string prompt,
        DateOnly todayLocal,
        DateOnly preferredDate,
        List<CandidateShowtime> candidates,
        out string? missingMovie)
    {
        missingMovie = null;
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
                var words = SignificantTitleWords(titleNorm);
                score += words.Count(w => Regex.IsMatch(norm, $@"\b{Regex.Escape(w)}\b")) * 60;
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

        if (best is not null && !MatchesExplicitMovieIfAny(prompt, best, candidates, out missingMovie))
            return null;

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
