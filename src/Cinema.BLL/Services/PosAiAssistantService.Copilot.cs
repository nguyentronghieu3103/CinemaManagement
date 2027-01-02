using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Cinema.BLL.Services;

public sealed partial class PosAiAssistantService
{
    // =========================================================================
    // P1 — STATEFUL TRANSACTION MEMORY (PER EMPLOYEE, 15-MIN EXPIRY)
    // =========================================================================
    private sealed record PosAiBookingDraft(
        string MovieTitle,
        int ShowtimeId,
        DateOnly ShowDate,
        string ShowTimeText,
        string FormatCode,
        int SeatCount,
        string SeatType,
        string[] SelectedSeats,
        string[] ExcludedSeats,
        bool HasPinnedSeats,
        decimal EstimatedTicketTotal,
        decimal EstimatedProductTotal,
        DateTime UpdatedAtUtc);

    private sealed record PosAiPendingClarification(
        string OriginalPrompt,
        DateTime CreatedAtUtc);

    private sealed record PosAiPendingMovieChoice(
        string DraftMovieTitle,
        string OtherMovieTitle,
        string PendingModificationMessage,
        DateTime CreatedAtUtc);

    private static readonly ConcurrentDictionary<int, PosAiBookingDraft> ActiveDrafts = new();
    private static readonly ConcurrentDictionary<int, (string MovieTitle, DateTime AskedAtUtc)> LastAskedMovies = new();
    private static readonly ConcurrentDictionary<int, PosAiPendingClarification> PendingClarifications = new();
    private static readonly ConcurrentDictionary<int, PosAiPendingMovieChoice> PendingMovieChoices = new();

    private static PosAiBookingDraft? GetFreshDraft(int employeeId)
    {
        if (ActiveDrafts.TryGetValue(employeeId, out var d) && (DateTime.UtcNow - d.UpdatedAtUtc).TotalMinutes <= 15)
            return d;
        ActiveDrafts.TryRemove(employeeId, out _);
        return null;
    }

    private static string? GetFreshLastAskedMovie(int employeeId)
    {
        if (LastAskedMovies.TryGetValue(employeeId, out var m) && (DateTime.UtcNow - m.AskedAtUtc).TotalMinutes <= 10)
            return m.MovieTitle;
        LastAskedMovies.TryRemove(employeeId, out _);
        return null;
    }

    private static PosAiPendingClarification? GetFreshPendingClarification(int employeeId)
    {
        if (PendingClarifications.TryGetValue(employeeId, out var p) && (DateTime.UtcNow - p.CreatedAtUtc).TotalMinutes <= 5)
            return p;
        PendingClarifications.TryRemove(employeeId, out _);
        return null;
    }

    private static PosAiPendingMovieChoice? GetFreshPendingMovieChoice(int employeeId)
    {
        if (PendingMovieChoices.TryGetValue(employeeId, out var c) && (DateTime.UtcNow - c.CreatedAtUtc).TotalMinutes <= 5)
            return c;
        PendingMovieChoices.TryRemove(employeeId, out _);
        return null;
    }

    [GeneratedRegex(@"(?<!\d)(?:\+84|0)(?:[\s.\-]?\d){9}(?!\d)")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"\b(?:ORD|POS|WEB|FNB)-[A-Z0-9-]{4,40}\b", RegexOptions.IgnoreCase)]
    private static partial Regex OrderCodeRegex();

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\b(\d{1,2})[/\-.](\d{1,2})[/\-.](\d{4})\b")]
    private static partial Regex BirthDateRegex();

    [GeneratedRegex(@"\b(\d{4})[/\-.](\d{1,2})[/\-.](\d{1,2})\b")]
    private static partial Regex IsoBirthDateRegex();

    [GeneratedRegex(@"(?:sinh\s+)?ng[àa]y\s+(\d{1,2})\s+th[áa]ng\s+(\d{1,2})\s+n[ăa]m\s+(\d{4})\b", RegexOptions.IgnoreCase)]
    private static partial Regex ViProseBirthDateRegex();

    // =========================================================================
    // #2 — AI SOI LỆCH TIỀN MẶT & SOẠN GIẢI TRÌNH KẾT CA (SHIFT VARIANCE COPILOT)
    // =========================================================================
    public async Task<PosAiShiftVarianceResult> AnalyzeShiftVarianceAsync(
        int employeeId,
        PosAiShiftVarianceRequest request,
        CancellationToken ct = default)
    {
        var shift = await db.Shifts.AsNoTracking()
            .Where(s => s.ShiftId == request.ShiftId && s.EmployeeUserId == employeeId)
            .Select(s => new
            {
                s.ShiftId,
                s.ShiftCode,
                s.ShiftLabel,
                s.TerminalCode,
                s.OpeningCash,
                s.CashReceived,
                s.CashRefunded
            })
            .SingleOrDefaultAsync(ct);

        if (shift is null)
        {
            return new(false, 0, 0,
                "Không tìm thấy ca làm việc của bạn để kiểm tra.",
                string.Empty, "POS Copilot", []);
        }

        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.ShiftId == shift.ShiftId && o.PaidAtUtc != null &&
                        (o.Status == "Paid" || o.Status == "Refunded"))
            .OrderByDescending(o => o.PaidAtUtc)
            .Select(o => new
            {
                o.OrderCode,
                Amount = o.TotalAmount ?? 0m,
                o.PaymentMethod,
                o.PaidAtUtc
            })
            .ToListAsync(ct);

        var cashRefunds = await db.RefundRequests.AsNoTracking()
            .Where(r => r.CashRefundShiftId == shift.ShiftId && r.Status == "Refunded" &&
                        r.RefundMethod == "Cash" && r.ProcessedAtUtc != null)
            .Select(r => new
            {
                OrderCode = r.Order.OrderCode,
                Amount = r.RefundAmount ?? 0m,
                r.ProcessedAtUtc
            })
            .ToListAsync(ct);

        decimal cashSales = shift.CashReceived ?? orders.Where(o => o.PaymentMethod == "Cash").Sum(o => o.Amount);
        decimal cashRefundTotal = shift.CashRefunded ?? cashRefunds.Sum(r => r.Amount);
        decimal expectedCash = shift.OpeningCash + cashSales - cashRefundTotal;
        decimal variance = request.CountedCash - expectedCash;
        decimal absVar = Math.Abs(variance);

        if (variance == 0)
        {
            return new(true, expectedCash, 0,
                "Quỹ tiền mặt đã khớp tuyệt đối với sổ sách trong ca (chênh lệch 0đ). Bạn có thể gửi bàn giao ngay!",
                "Quỹ tiền mặt cuối ca khớp 100% với doanh thu hệ thống.",
                "POS Live DB", []);
        }

        // Find orders/refunds matching or close to the variance amount
        var suspected = new List<(string Code, string Reason, decimal Amount)>();
        foreach (var o in orders)
        {
            if (o.Amount == absVar)
            {
                string hint = variance < 0 && o.PaymentMethod == "Cash"
                    ? "Thu tiền mặt nhưng nghi ngờ khách thực tế chuyển khoản/VNPAY"
                    : variance > 0 && o.PaymentMethod != "Cash"
                        ? $"Ghi nhận {o.PaymentMethod} nhưng nghi ngờ thực tế thu tiền mặt"
                        : $"Trùng khớp đúng khoản lệch ({o.PaymentMethod})";
                suspected.Add((o.OrderCode, hint, o.Amount));
            }
            else if (absVar >= 10000m && Math.Abs(o.Amount - absVar) <= 20000m)
            {
                suspected.Add((o.OrderCode, $"Số tiền gần khớp khoản lệch ({o.PaymentMethod})", o.Amount));
            }
        }

        foreach (var r in cashRefunds)
        {
            if (r.Amount == absVar)
                suspected.Add((r.OrderCode, "Đơn hoàn tiền mặt trùng khớp khoản lệch", r.Amount));
        }

        string[] suspectedCodes = suspected.Select(s => s.Code).Distinct().Take(5).ToArray();
        string direction = variance < 0 ? "thiếu" : "thừa";
        string varMoney = absVar.ToString("N0", ViCulture) + "đ";

        var sbContext = new StringBuilder();
        sbContext.AppendLine($"Ca: {shift.ShiftLabel} ({shift.TerminalCode}, {shift.ShiftCode})");
        sbContext.AppendLine($"Quỹ đầu ca: {shift.OpeningCash.ToString("N0", ViCulture)}đ | Thu tiền mặt: {cashSales.ToString("N0", ViCulture)}đ | Hoàn tiền mặt: {cashRefundTotal.ToString("N0", ViCulture)}đ");
        sbContext.AppendLine($"Tiền mặt hệ thống yêu cầu: {expectedCash.ToString("N0", ViCulture)}đ | Thực đếm: {request.CountedCash.ToString("N0", ViCulture)}đ | Chênh lệch: {direction} {varMoney}");
        sbContext.AppendLine($"Tổng số hóa đơn trong ca: {orders.Count} (Tiền mặt: {orders.Count(o => o.PaymentMethod == "Cash")}, VNPAY/QR: {orders.Count(o => o.PaymentMethod != "Cash")})");
        if (suspected.Count > 0)
        {
            sbContext.AppendLine("Các đơn trùng/gần khớp khoản lệch:");
            foreach (var s in suspected.Take(5))
                sbContext.AppendLine($"- {s.Code}: {s.Amount.ToString("N0", ViCulture)}đ — {s.Reason}");
        }
        else
        {
            sbContext.AppendLine("Không có hóa đơn đơn lẻ nào trùng khớp đúng số tiền lệch (có thể do thối nhầm tiền lẻ hoặc nhập nhầm quỹ đầu ca).");
        }

        string systemPrompt =
            "Bạn là trợ lý kế toán quầy rạp chiếu phim Storyline Cinema. " +
            "Dựa trên dữ liệu ca bên dưới, trả về DUY NHẤT 1 JSON object hợp lệ (KHÔNG markdown):\n" +
            "{ \"analysis\": \"Phân tích ngắn gọn 2-3 câu chỉ rõ nguyên nhân nghi ngờ và mã đơn cần rà lại\", " +
            "\"suggestedNote\": \"Mẫu ghi chú giải trình bàn giao ca lịch sự, ngắn gọn <= 350 ký tự để gửi Quản lý duyệt\" }\n" +
            "Quy tắc: Không bịa mã đơn không có trong dữ liệu. Không dùng markdown ** hoặc ###.\n\n" +
            sbContext;

        var (aiRaw, poweredBy) = await TryCallLlmTextAsync(systemPrompt, "Hãy phân tích khoản lệch tiền mặt và soạn ghi chú giải trình giúp mình.", [], ct, maxTokens: 700, temperature: 0.25);

        string analysis;
        string suggestedNote;
        if (!string.IsNullOrWhiteSpace(aiRaw) && TryReadTwoJsonFields(aiRaw, "analysis", "suggestedNote", out var a, out var n))
        {
            analysis = a;
            suggestedNote = n.Length > 450 ? n[..450] : n;
        }
        else
        {
            poweredBy = "POS Live DB";
            if (suspected.Count > 0)
            {
                string codesText = string.Join(", ", suspected.Take(3).Select(s => $"{s.Code} ({s.Amount.ToString("N0", ViCulture)}đ)"));
                analysis = $"Quỹ tiền mặt cuối ca đang {direction} {varMoney}. Hệ thống phát hiện hóa đơn có số tiền trùng/gần khớp khoản lệch: {codesText}. Bạn nên đối chiếu lại phương thức thanh toán (Tiền mặt ↔ VNPAY) của các đơn này trước khi chốt ca.";
                suggestedNote = $"Báo cáo chênh lệch cuối ca ({direction} {varMoney}): Đã kiểm đếm lại quỹ tiền mặt và nghi ngờ nhầm lẫn phương thức thanh toán/thối tiền ở hóa đơn {string.Join(", ", suspectedCodes.Take(3))}. Kính đề nghị Quản lý đối soát hỗ trợ.";
            }
            else
            {
                analysis = $"Quỹ tiền mặt cuối ca đang {direction} {varMoney}. Không có hóa đơn đơn lẻ nào trùng đúng số tiền này — khả năng do nhầm tiền thối lẻ cho khách hoặc đếm nhầm mệnh giá tiền.";
                suggestedNote = $"Báo cáo chênh lệch cuối ca ({direction} {varMoney}): Đã kiểm đếm lại toàn bộ mệnh giá tiền mặt trong két, không phát hiện hóa đơn trùng khớp trực tiếp, nghi ngờ sai sót trong quá trình trả tiền thối. Đề nghị Quản lý xem xét duyệt ca.";
            }
        }

        return new(true, expectedCash, variance, analysis, suggestedNote, poweredBy, suspectedCodes);
    }

    // =========================================================================
    // #3 — AI GỢI Ý BÁN CHÉO & TỐI ƯU QUYỀN LỢI HỘI VIÊN (SMART UPSELL)
    // =========================================================================
    public async Task<PosAiUpsellResult> SuggestUpsellAsync(
        int employeeId,
        PosAiUpsellRequest request,
        CancellationToken ct = default)
    {
        var products = (await concessionService.GetCatalogAsync(employeeId, null, ct))
            .Where(p => p.AvailableQuantity > 0)
            .ToList();

        var tips = new List<string>();

        // 1. Loyalty & free ticket tip (highest value for customer)
        if (!string.IsNullOrWhiteSpace(request.MemberName))
        {
            bool eligibleFor2D = request.HasFreeTicket && request.SeatCount > 0;
            if (eligibleFor2D && request.ShowtimeId is int stId)
            {
                string? fmt = await db.Showtimes.AsNoTracking()
                    .Where(s => s.ShowtimeId == stId)
                    .Select(s => s.FormatCode)
                    .FirstOrDefaultAsync(ct);
                if (!string.IsNullOrWhiteSpace(fmt) && !fmt.Equals("2D", StringComparison.OrdinalIgnoreCase))
                    eligibleFor2D = false;
            }

            if (eligibleFor2D)
            {
                tips.Add($"Hội viên {request.MemberName} ({request.MemberTier}) đang có quyền VÉ 2D MIỄN PHÍ — nhắc khách tick ô \"Dùng quyền vé 2D\" để được giảm ngay!");
            }
            else if (request.MemberPoints >= PosMemberPolicy.PointsPerDiscount && request.OrderTotal > 0)
            {
                long usablePoints = (request.MemberPoints / PosMemberPolicy.PointsPerDiscount) * PosMemberPolicy.PointsPerDiscount;
                decimal rawDiscount = PosMemberPolicy.GetDiscount(usablePoints);
                decimal cappedDiscount = Math.Min(rawDiscount, request.OrderTotal);
                tips.Add($"Hội viên {request.MemberName} ({request.MemberTier}) có {request.MemberPoints.ToString("N0", ViCulture)} điểm — có thể dùng giảm tới {cappedDiscount.ToString("N0", ViCulture)}đ trên đơn này.");
            }
            else
            {
                tips.Add($"Hội viên {request.MemberName} ({request.MemberTier}, {request.MemberPoints.ToString("N0", ViCulture)} điểm) sẽ được tích thêm điểm sau khi thanh toán.");
            }
        }
        else if (request.SeatCount > 0 && request.OrderTotal >= 150000m)
        {
            tips.Add("Khách chưa gắn hội viên — mời khách đọc SĐT để tích điểm (1 điểm / 1.000đ tiền vé).");
        }

        // 2. Smart combo upsell based on seats & current cart
        if (request.ConcessionCount == 0 && products.Count > 0)
        {
            bool hasSweetbox = request.SeatTypes.Any(t => t.Equals("Sweetbox", StringComparison.OrdinalIgnoreCase));
            var combo = products
                .Where(p => p.Category.Equals("Combo", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => hasSweetbox || request.SeatCount >= 2 ? (p.Name.Contains("Đôi", StringComparison.OrdinalIgnoreCase) || p.Name.Contains("2", StringComparison.OrdinalIgnoreCase) ? 0 : 1) : 0)
                .ThenBy(p => p.Price)
                .FirstOrDefault()
                ?? products.OrderBy(p => p.Price).FirstOrDefault();

            if (combo is not null)
            {
                string audience = hasSweetbox ? "Khách mua ghế đôi Sweetbox"
                    : request.SeatCount >= 3 ? $"Nhóm {request.SeatCount} khách"
                    : request.SeatCount == 2 ? "Khách đi 2 người"
                    : "Khách chưa chọn bắp nước";
                tips.Add($"{audience} — gợi ý thêm {combo.Name} ({combo.Price.ToString("N0", ViCulture)}đ) để tiết kiệm hơn mua lẻ.");
            }
        }

        string finalTip = tips.Count > 0
            ? string.Join(" · ", tips)
            : request.ConcessionCount > 0
                ? "Đơn hàng đã đầy đủ vé và bắp nước. Chúc bạn thanh toán nhanh gọn!"
                : "Đơn hàng sẵn sàng thanh toán. Chúc bạn thao tác nhanh gọn!";

        return new PosAiUpsellResult(finalTip, "POS Smart Upsell");
    }

    // =========================================================================
    // #4 — AI SOẠN LÝ DO CHUẨN CHO HỦY VÉ / HOÀN TÁC SOÁT VÉ
    // =========================================================================
    public async Task<PosAiDraftNoteResult> DraftNoteAsync(
        int employeeId,
        PosAiDraftNoteRequest request,
        CancellationToken ct = default)
    {
        string shortInput = (request.ShortInput ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(shortInput))
        {
            return new(false, "Vui lòng nhập vài từ mô tả ngắn trước khi bấm AI Soạn lý do.", "POS Copilot");
        }

        bool isUndo = string.Equals(request.ContextType, "UndoCheckIn", StringComparison.OrdinalIgnoreCase);
        int maxLen = isUndo ? PosCheckInUndo.MaxReasonLength : 380;

        string systemPrompt = isUndo
            ? "Bạn là trợ lý nghiệp vụ rạp chiếu phim Storyline Cinema. Hãy viết lại ghi chú vắn tắt của nhân viên thành 1 câu lý do HOÀN TÁC SOÁT VÉ rõ ràng, lịch sự, chuyên nghiệp để lưu Nhật ký kiểm toán (Admin xem). " +
              $"Giới hạn tối đa {maxLen} ký tự, chỉ trả về đúng nội dung câu lý do (không ngoặc kép, không markdown, không giải thích thêm).\n" +
              $"Ngữ cảnh: Ghế {request.SeatCodes ?? "—"}."
            : "Bạn là trợ lý nghiệp vụ rạp chiếu phim Storyline Cinema. Hãy viết lại ghi chú vắn tắt của nhân viên thành 1 đoạn ghi chú YÊU CẦU HỦY VÉ / HOÀN TIỀN rõ ràng, lịch sự, đầy đủ thông tin để Quản lý duyệt nhanh. " +
              $"Giới hạn tối đa {maxLen} ký tự, chỉ trả về đúng nội dung ghi chú (không ngoặc kép, không markdown, không giải thích thêm).\n" +
              $"Ngữ cảnh: Hóa đơn {request.OrderCode ?? "—"}, Nhóm lý do: {request.ReasonCategory ?? "Chưa chọn"}.";

        var (aiText, poweredBy) = await TryCallLlmTextAsync(systemPrompt, shortInput, [], ct, maxTokens: 320, temperature: 0.3);
        if (!string.IsNullOrWhiteSpace(aiText))
        {
            string cleaned = aiText.Trim().Trim('"', '\'', '“', '”');
            if (cleaned.Length > maxLen)
                cleaned = cleaned[..maxLen];
            return new(true, cleaned, poweredBy);
        }

        string fallback = isUndo
            ? $"Đề nghị hoàn tác trạng thái soát vé cho ghế {request.SeatCodes ?? "đã chọn"} do: {shortInput}, để mở lại vé cho khách quét vào cổng."
            : $"Đề nghị Quản lý duyệt hủy vé và hoàn tiền cho hóa đơn {request.OrderCode ?? "này"} ({request.ReasonCategory ?? "Yêu cầu tại quầy"}). Chi tiết tình huống: {shortInput}.";
        if (fallback.Length > maxLen)
            fallback = fallback[..maxLen];

        return new(true, fallback, "POS Smart Template");
    }

    // =========================================================================
    // #5 + #6 — CHATBOX TRỢ LÝ AI NỘI BỘ (BÉ BẮP POS) + ACTION BUTTONS
    // =========================================================================
    public async Task<PosAiChatResult> ChatAsync(
        int employeeId,
        PosAiChatRequest request,
        CancellationToken ct = default)
    {
        string message = (request.Message ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            return new(
                "Chào đồng nghiệp! Mình là Bé Bắp POS — trợ lý vận hành quầy Storyline Cinema. Bạn cần tra suất chiếu, kiểm tra ca hiện tại, tra mã đơn hay tìm hội viên theo SĐT cứ nhắn mình nhé!",
                "Bé Bắp POS",
                [
                    new("Mở Bán vé", "OpenTicketSales"),
                    new("Mở Soát vé", "OpenCheckIn"),
                    new("Xem Quản lý ca", "OpenShifts")
                ]);
        }

        if (message.Length > 400)
        {
            return new(
                $"Tin nhắn quá dài ({message.Length}/400 ký tự). Vui lòng nhập ngắn gọn hơn để AI xử lý chính xác.",
                "POS Validation",
                []);
        }

        // AI-02: Explicit empty History list (Count == 0) signals a fresh or reset conversation -> clear previous customer's draft!
        if (request.History is { Count: 0 })
        {
            ActiveDrafts.TryRemove(employeeId, out _);
            LastAskedMovies.TryRemove(employeeId, out _);
            PendingClarifications.TryRemove(employeeId, out _);
            PendingMovieChoices.TryRemove(employeeId, out _);
        }

        // =========================================================================
        // UNIFIED AI AGENT ROUTER — Box Chat làm được TẤT CẢ tác vụ của các nút AI!
        // =========================================================================
        if (await TryHandleUnifiedAgentCommandAsync(employeeId, message, request.History, request.ScreenContext, ct) is { } agentResult)
            return agentResult;

        DateTime nowUtc = DateTime.UtcNow;
        DateOnly todayLocal = DateOnly.FromDateTime(new DateTimeOffset(nowUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DateTime);
        DateTime startTodayUtc = new DateTimeOffset(todayLocal.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;
        DateTime endRangeUtc = startTodayUtc.AddDays(2);

        // 1. Live SQL context: upcoming showtimes (today & tomorrow)
        var upcomingShowtimes = await db.Showtimes.AsNoTracking().ForSaleAt(db, nowUtc)
            .Where(s => s.StartsAtUtc >= nowUtc && s.StartsAtUtc < endRangeUtc)
            .OrderBy(s => s.StartsAtUtc)
            .Take(25)
            .Select(s => new
            {
                s.ShowtimeId,
                s.MovieId,
                s.Movie.Title,
                s.Movie.AgeRating,
                s.StartsAtUtc,
                s.Auditorium.AuditoriumName,
                s.FormatCode,
                SoldOrHeld = db.ShowtimeSeats.WithVisibleLayout().Count(ss =>
                    ss.ShowtimeId == s.ShowtimeId &&
                    (ss.IsBlocked || !ss.Seat.IsActive || ss.HoldUntilUtc > nowUtc ||
                     db.Tickets.Any(t => t.ShowtimeId == ss.ShowtimeId && t.SeatId == ss.SeatId && t.CancelledAtUtc == null))),
                TotalSeats = db.Seats.WithVisibleLayout().Count(seat => seat.AuditoriumId == s.AuditoriumId)
            })
            .ToListAsync(ct);

        // 2. Live SQL context: employee's current open shift
        var openShift = await db.Shifts.AsNoTracking()
            .Where(s => s.EmployeeUserId == employeeId && s.Status == "Open")
            .Select(s => new
            {
                s.ShiftId,
                s.ShiftCode,
                s.ShiftLabel,
                s.TerminalCode,
                s.OpeningCash,
                s.OpenedAtUtc
            })
            .FirstOrDefaultAsync(ct);

        string shiftBlock;
        if (openShift is not null)
        {
            var shiftOrders = await db.Orders.AsNoTracking()
                .Where(o => o.ShiftId == openShift.ShiftId && o.PaidAtUtc != null && (o.Status == "Paid" || o.Status == "Refunded"))
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Count = g.Count(),
                    Cash = g.Sum(o => o.PaymentMethod == "Cash" ? o.TotalAmount ?? 0 : 0),
                    Bank = g.Sum(o => o.PaymentMethod != "Cash" ? o.TotalAmount ?? 0 : 0)
                })
                .SingleOrDefaultAsync(ct);

            decimal cashRefunded = await db.RefundRequests.AsNoTracking()
                .Where(r => r.CashRefundShiftId == openShift.ShiftId && r.Status == "Refunded" && r.RefundMethod == "Cash")
                .SumAsync(r => r.RefundAmount ?? 0m, ct);

            decimal expectedCash = openShift.OpeningCash + (shiftOrders?.Cash ?? 0) - cashRefunded;
            shiftBlock = $"Đang mở ca {openShift.ShiftLabel} tại quầy {openShift.TerminalCode} (mở lúc {new DateTimeOffset(openShift.OpenedAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset):HH:mm}). " +
                $"Đã bán {shiftOrders?.Count ?? 0} đơn | Tiền mặt thu: {(shiftOrders?.Cash ?? 0).ToString("N0", ViCulture)}đ | VNPAY/QR: {(shiftOrders?.Bank ?? 0).ToString("N0", ViCulture)}đ | Hoàn tiền mặt: {cashRefunded.ToString("N0", ViCulture)}đ | Tiền mặt dự kiến trong két: {expectedCash.ToString("N0", ViCulture)}đ.";
        }
        else
        {
            shiftBlock = "Nhân viên hiện CHƯA MỞ CA làm việc.";
        }

        // 3. Optional live lookup: Phone -> Member (supports multiple phones, +84 & spaced), OrderCode -> Order
        var actions = new List<PosAiActionDto>();
        string memberLookupBlock = string.Empty;
        var phoneMatches = PhoneRegex().Matches(message)
            .Select(m => NormalizePhone(m.Value))
            .Distinct()
            .Take(3)
            .ToList();
        if (phoneMatches.Count > 0)
        {
            var lookupLines = new List<string>();
            foreach (string phone in phoneMatches)
            {
                var member = await db.Members.AsNoTracking()
                    .Where(m => m.Phone == phone)
                    .Select(m => new { m.FullName, m.TierCode, m.SpendablePoints, m.IsActive })
                    .FirstOrDefaultAsync(ct);

                if (member is not null)
                {
                    lookupLines.Add($"• SĐT {MaskPhone(phone)}: Hội viên {member.FullName}, hạng {member.TierCode}, điểm khả dụng {member.SpendablePoints.ToString("N0", ViCulture)}, trạng thái {(member.IsActive ? "Hoạt động" : "Đang khóa")}.");
                    actions.Add(new($"Mở Hội viên {member.FullName}", "OpenMembers", phone));
                }
                else
                {
                    lookupLines.Add($"• SĐT {MaskPhone(phone)}: Chưa có tài khoản hội viên trong hệ thống.");
                    if (actions.All(a => a.ActionType != "OpenMembers"))
                        actions.Add(new("Mở mục Thành viên", "OpenMembers", phone));
                }
            }
            memberLookupBlock = string.Join("\n", lookupLines);
        }

        string orderLookupBlock = string.Empty;
        var orderMatch = OrderCodeRegex().Match(message);
        string? targetOrderCode = orderMatch.Success
            ? orderMatch.Value.ToUpperInvariant()
            : request.ScreenContext?.OrderCode?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(targetOrderCode))
        {
            string code = targetOrderCode;
            var order = await db.Orders.AsNoTracking()
                .Where(o => o.OrderCode == code)
                .Select(o => new
                {
                    o.OrderCode,
                    o.Status,
                    Amount = o.TotalAmount ?? 0m,
                    o.PaymentMethod,
                    Movie = o.Showtime != null ? o.Showtime.Movie.Title : "Chỉ bán bắp nước",
                    TicketCount = db.Tickets.Count(t => t.OrderId == o.OrderId),
                    RefundStatus = db.RefundRequests.Where(r => r.OrderId == o.OrderId).OrderByDescending(r => r.RefundRequestId).Select(r => r.Status).FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct);

            if (order is not null)
            {
                string refundText = string.IsNullOrWhiteSpace(order.RefundStatus) ? "Chưa có yêu cầu hoàn" : $"Hoàn vé: {order.RefundStatus}";
                orderLookupBlock = $"Hóa đơn {order.OrderCode}: Trạng thái {order.Status}, tổng {order.Amount.ToString("N0", ViCulture)}đ ({order.PaymentMethod}), phim {order.Movie}, {order.TicketCount} vé ({refundText}).";
                if (orderMatch.Success)
                    actions.Add(new($"Mở Hóa đơn {order.OrderCode}", "OpenOrders", order.OrderCode));
            }
            else if (orderMatch.Success)
            {
                orderLookupBlock = $"Tra cứu hóa đơn {code}: Không tìm thấy trong hệ thống.";
                actions.Add(new("Mở Hóa đơn & Hủy vé", "OpenOrders", code));
            }
        }

        // Live screen-context showtime seat breakdown (Context-Aware UI)
        string screenContextBlock = string.Empty;
        if (request.ScreenContext is { } ctx)
        {
            var scSb = new StringBuilder();
            scSb.Append($"Màn hình đang mở: {ctx.ScreenName}.");
            if (!string.IsNullOrWhiteSpace(ctx.ShowtimeLabel))
                scSb.Append($" Suất đang xem: {ctx.ShowtimeLabel}.");
            if (ctx.ShowtimeId is int activeShowtimeId)
            {
                var map = await showtimeService.GetSeatMapAsync(activeShowtimeId, ct);
                if (map is not null)
                {
                    var byType = map.Seats
                        .Where(s => s.Availability == PosSeatAvailability.Available && s.Price.HasValue)
                        .GroupBy(s => s.SeatType)
                        .Select(g =>
                        {
                            string codes = string.Join(", ", g.OrderBy(s => s.Row).ThenBy(s => s.Column).Select(s => s.Code));
                            return $"{g.Key}: còn {g.Count()} ghế ({g.First().Price!.Value.ToString("N0", ViCulture)}đ) [mã ghế: {codes}]";
                        });
                    string breakdown = string.Join("; ", byType);
                    scSb.Append($" Ghế trống hiện tại của suất đang mở: {(string.IsNullOrEmpty(breakdown) ? "Hết ghế trống" : breakdown)}.");
                }
            }
            // PII Privacy Guardrail: only send member summary (with masked phone) when staff actually asks about this member
            string qNormCtx = NormalizeSearch(message);
            bool asksAboutMember = qNormCtx.Contains("khach nay") || qNormCtx.Contains("hoi vien") ||
                                   qNormCtx.Contains("thanh vien") || qNormCtx.Contains("diem") ||
                                   qNormCtx.Contains("hang") || qNormCtx.Contains("doi ");
            if (!string.IsNullOrWhiteSpace(ctx.MemberSummary) && asksAboutMember)
            {
                string maskedSummary = PhoneRegex().Replace(ctx.MemberSummary, m => MaskPhone(NormalizePhone(m.Value)));
                scSb.Append($" Hồ sơ hội viên đang mở: {maskedSummary}.");
            }
            screenContextBlock = scSb.ToString();
        }

        // 4. Contextual smart Action Buttons (STRICT matching — never attach wrong movie!)
        string qLower = message.ToLowerInvariant();
        string qNorm = NormalizeSearch(message);
        // Check "ca" on accented lowercase so "cả" ("lấy cả ba") NEVER false-positives as shift ("ca")!
        bool asksShift = Regex.IsMatch(qLower, @"\b(ca|kết ca|bàn giao ca|tiền mặt|lệch ca|doanh thu ca|mở ca)\b") ||
                         Regex.IsMatch(qNorm, @"\b(ket ca|ban giao ca|tien mat|lech ca|doanh thu ca|mo ca)\b");
        bool asksConcession = Regex.IsMatch(qNorm, @"\b(bap|nuoc|combo|caramel|snack|pepsi|coca)\b");

        // Record last asked movie for stateful multi-turn disambiguation (Scenario 6)
        var allMatchedShowtimes = upcomingShowtimes.Where(s =>
            SignificantTitleWords(NormalizeSearch(s.Title)).Any(w => Regex.IsMatch(qNorm, $@"\b{Regex.Escape(w)}\b"))).ToList();
        if (allMatchedShowtimes.Count > 0)
        {
            LastAskedMovies[employeeId] = (allMatchedShowtimes[0].Title, DateTime.UtcNow);
        }

        // P0.4 — Strict deterministic Price Q&A (NEVER fall back to another movie or wrong format!)
        if (qNorm.Contains("gia ve") || qNorm.Contains("gia bao nhieu") || qNorm.Contains("bao nhieu tien") || qNorm.Contains("het bao nhieu"))
        {
            string? reqFormat = qNorm.Contains("3d") ? "3D" : qNorm.Contains("2d") ? "2D" : null;
            if (allMatchedShowtimes.Count == 0)
            {
                if (ExplicitMovieRegex().Match(message) is { Success: true } missingMovieMatch)
                {
                    string missingTitle = Regex.Replace(missingMovieMatch.Groups[1].Value.Trim(), @"\s+(?:2d|3d|gia|co|bao|nhieu).*$", "", RegexOptions.IgnoreCase).Trim();
                    return new PosAiChatResult(
                        $"Hiện không có suất chiếu đang mở bán cho phim \"{missingTitle}\" để tra giá vé.",
                        "POS Live DB",
                        []);
                }
            }
            else
            {
                var targetShowtime = allMatchedShowtimes[0];
                if (reqFormat is not null)
                {
                    var fmtMatch = allMatchedShowtimes.FirstOrDefault(s => s.FormatCode.Equals(reqFormat, StringComparison.OrdinalIgnoreCase));
                    if (fmtMatch is null)
                    {
                        string availFmts = string.Join(", ", allMatchedShowtimes.Select(s => s.FormatCode).Distinct());
                        return new PosAiChatResult(
                            $"Phim {targetShowtime.Title} hiện không có suất định dạng {reqFormat} mở bán (chỉ có định dạng {availFmts}).",
                            "POS Live DB",
                            []);
                    }
                    targetShowtime = fmtMatch;
                }

                var prices = await PosTicketPricing.GetAsync(db, targetShowtime.ShowtimeId, targetShowtime.FormatCode, targetShowtime.StartsAtUtc, ct);
                int qty = ExtractFinalRequestedSeatCount(message, out _) ?? 1;
                var priceLines = prices.OrderBy(kv => kv.Value).Select(kv =>
                    qty > 1
                        ? $"• {kv.Key}: {kv.Value.ToString("N0", ViCulture)}đ/vé → {qty} vé = {(kv.Value * qty).ToString("N0", ViCulture)}đ"
                        : $"• {kv.Key}: {kv.Value.ToString("N0", ViCulture)}đ/vé");
                var stLocal = new DateTimeOffset(targetShowtime.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                return new PosAiChatResult(
                    $"Giá vé {targetShowtime.Title} ({targetShowtime.FormatCode} · {stLocal:HH:mm dd/MM}):\n{string.Join("\n", priceLines)}",
                    "POS Live DB",
                    [new($"Mở suất {targetShowtime.Title} {stLocal:HH:mm}", "OpenShowtime", targetShowtime.ShowtimeId.ToString(CultureInfo.InvariantCulture))]);
            }
        }

        if (actions.Count == 0)
        {
            var matchedShowtime = allMatchedShowtimes.FirstOrDefault();

            if (matchedShowtime is not null)
            {
                var stLocal = new DateTimeOffset(matchedShowtime.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                actions.Add(new($"Mở suất {matchedShowtime.Title} {stLocal:HH:mm}", "OpenShowtime", matchedShowtime.ShowtimeId.ToString(CultureInfo.InvariantCulture)));
            }
            else if (qNorm.Contains("sap chieu") || qNorm.Contains("suat gan nhat"))
            {
                var first = upcomingShowtimes.FirstOrDefault();
                if (first is not null)
                {
                    var stLocal = new DateTimeOffset(first.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                    actions.Add(new($"Mở suất {first.Title} {stLocal:HH:mm}", "OpenShowtime", first.ShowtimeId.ToString(CultureInfo.InvariantCulture)));
                }
            }

            if (asksShift)
                actions.Add(new("Mở Quản lý ca", "OpenShifts"));
            if (qNorm.Contains("soat") || qNorm.Contains("quet") || qNorm.Contains("cong"))
                actions.Add(new("Mở Soát vé", "OpenCheckIn"));
            if (Regex.IsMatch(qNorm, @"\b(hoan|huy|hoa don)\b"))
                actions.Add(new("Mở Hóa đơn & Hủy vé", "OpenOrders"));
            if (qNorm.Contains("hoi vien") || qNorm.Contains("thanh vien") || qNorm.Contains("diem"))
                actions.Add(new("Mở Thành viên", "OpenMembers"));
            if (actions.Count == 0 && (qNorm.Contains("ban ve") || qNorm.Contains("dat ve") || qNorm.Contains("mua ve") || qNorm.Contains("lich chieu")))
                actions.Add(new("Mở màn Bán vé", "OpenTicketSales"));
        }

        // 5. Build Staff Copilot system prompt
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là Bé Bắp POS — trợ lý AI nội bộ thân thiện, nhanh gọn, chính xác cho nhân viên quầy rạp Storyline Cinema.");
        sb.AppendLine("Trả lời bằng tiếng Việt ngắn gọn (tối đa 4-6 dòng), rõ ý, dễ đọc ngay tại quầy. KHÔNG dùng markdown thô (**in đậm**, ###, |).");
        sb.AppendLine("Chỉ sử dụng dữ liệu thật bên dưới, không bịa số liệu.");
        sb.AppendLine();
        sb.AppendLine($"[Ca hiện tại của nhân viên]\n{shiftBlock}");
        if (!string.IsNullOrEmpty(screenContextBlock))
            sb.AppendLine($"\n[Ngữ cảnh màn hình nhân viên đang mở — ưu tiên trả lời theo đây nếu nhân viên nói 'đơn này', 'suất này', 'khách này']\n{screenContextBlock}");
        if (!string.IsNullOrEmpty(memberLookupBlock))
            sb.AppendLine($"\n[Kết quả tra hội viên]\n{memberLookupBlock}");
        if (!string.IsNullOrEmpty(orderLookupBlock))
            sb.AppendLine($"\n[Kết quả tra hóa đơn]\n{orderLookupBlock}");
        sb.AppendLine("\n[Suất chiếu sắp tới hôm nay & ngày mai]");
        if (upcomingShowtimes.Count > 0)
        {
            foreach (var s in upcomingShowtimes.Take(12))
            {
                var local = new DateTimeOffset(s.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                int rem = Math.Max(0, s.TotalSeats - s.SoldOrHeld);
                sb.AppendLine($"- {s.Title} ({s.AgeRating}, {s.FormatCode}) | {local:dd/MM HH:mm} | {s.AuditoriumName} | Còn {rem}/{s.TotalSeats} ghế");
            }
        }
        else
        {
            sb.AppendLine("- Hiện chưa còn suất chiếu nào mở bán trong 2 ngày tới.");
        }
        var rewardCatalog = await CustomerRewards.CatalogAsync(db, rewardOptions, ct);
        string rewardSummary = string.Join(", ", rewardCatalog
            .Where(r => r.UnavailableReason is null && r.Cost > 0)
            .Select(r => $"{r.Title} ({r.Cost.ToString("N0", ViCulture)} điểm)"));

        sb.AppendLine("\n[Quy trình quầy & Chính sách hội viên (đồng bộ 100% với Web)]");
        sb.AppendLine($"- Điểm hội viên: Tích 1 điểm / {PosMemberPolicy.AmountPerPoint.ToString("N0", ViCulture)}đ tiền vé (Gold từ {PosMemberPolicy.GoldThreshold.ToString("N0", ViCulture)} điểm hạng nhân {PosMemberPolicy.GoldMultiplier:0.#}x; Diamond từ {PosMemberPolicy.DiamondThreshold.ToString("N0", ViCulture)} điểm hạng nhân {PosMemberPolicy.DiamondMultiplier:0.#}x).");
        sb.AppendLine($"- Dùng điểm giảm giá: Trừ trực tiếp ở màn Thanh toán ({PosMemberPolicy.PointsPerDiscount} điểm = {PosMemberPolicy.GetDiscount(PosMemberPolicy.PointsPerDiscount).ToString("N0", ViCulture)}đ).");
        sb.AppendLine($"- Đổi điểm lấy quà / Vé miễn phí: CÓ hỗ trợ đổi điểm! Danh mục hiện tại: {(string.IsNullOrEmpty(rewardSummary) ? "Vé 2D miễn phí (1.000 điểm)" : rewardSummary)}. Hội viên đổi quà trên tài khoản Web và có thể tick 'Dùng quyền vé 2D' ngay tại quầy POS hoặc Web.");
        sb.AppendLine("- Hủy vé & Hoàn tiền: Nhân viên tạo yêu cầu ở mục Hóa đơn -> Quản lý duyệt -> Nhân viên xác nhận chi hoàn. Quầy bán nhầm được miễn phí hoàn nếu gửi trong khung giờ cho phép.");
        sb.AppendLine("- Soát vé: Chọn đúng suất chiếu đang mở cổng -> quét QR hoặc nhập mã vé -> Xác nhận qua cổng (phím Space). Nhầm thì bấm Hoàn tác và ghi rõ lý do.");

        var history = (request.History ?? [])
            .TakeLast(6)
            .Select(h => (Role: h.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user", Text: h.Text))
            .ToList();

        var (reply, poweredBy) = await TryCallLlmTextAsync(sb.ToString(), message, history, ct, maxTokens: 900, temperature: 0.45);
        if (string.IsNullOrWhiteSpace(reply))
        {
            poweredBy = "POS Live DB";
            if (!string.IsNullOrEmpty(memberLookupBlock))
                reply = memberLookupBlock;
            else if (!string.IsNullOrEmpty(orderLookupBlock))
                reply = orderLookupBlock;
            else if (!string.IsNullOrEmpty(screenContextBlock) && (qNorm.Contains("suat nay") || qNorm.Contains("ghe") || qNorm.Contains("don nay") || qNorm.Contains("khach nay")))
                reply = screenContextBlock;
            else if (Regex.IsMatch(qNorm, @"^(xin chao|chao|hello|hi|hey)\b") || !message.Any(char.IsLetterOrDigit))
                reply = "Chào đồng nghiệp! Mình là Bé Bắp POS. Bạn cần tra suất chiếu, kiểm tra ca, tìm hội viên/mã đơn hay đặt vé nhanh cứ nhắn mình nhé!";
            else if (qNorm.Contains("hoan ve") || qNorm.Contains("huy ve") || qNorm.Contains("quy dinh hoan"))
                reply = "Quy định hoàn/hủy vé: Nhân viên tạo yêu cầu hoàn ở mục Hóa đơn -> Quản lý duyệt -> Nhân viên xác nhận chi hoàn. Trường hợp quầy bán nhầm được miễn phí hoàn nếu gửi trong khung giờ cho phép.";
            else if (qNorm.Contains("nhu the nao") || qNorm.Contains("huong dan") || qNorm.Contains("chi cach") || qNorm.Contains("lam the nao"))
                reply = "Quy trình bán vé trên POS:\n1. Chọn phim & suất chiếu (hoặc gõ vào thanh AI Bán vé nhanh).\n2. Chọn ghế trống liền kề trên sơ đồ -> bấm Tiếp tục.\n3. Chọn bắp nước/combo (nếu khách mua) -> bấm Tiếp tục.\n4. Gắn SĐT hội viên (nếu có) và thu Tiền mặt hoặc VNPAY-QR -> In vé.";
            else if (qNorm.Contains("gia ve") || qNorm.Contains("gia bao nhieu") || qNorm.Contains("bao nhieu tien"))
            {
                var matchedSt = allMatchedShowtimes.FirstOrDefault();
                if (matchedSt is null && ExplicitMovieRegex().Match(message) is { Success: true } missingMPrice)
                {
                    string missingTitle = Regex.Replace(missingMPrice.Groups[1].Value.Trim(), @"\s+(?:2d|3d|gia|co|bao|nhieu).*$", "", RegexOptions.IgnoreCase).Trim();
                    reply = $"Hiện không có suất chiếu đang mở bán cho phim \"{missingTitle}\" để tra giá vé.";
                }
                else if (matchedSt is null)
                {
                    var sample = upcomingShowtimes.FirstOrDefault();
                    if (sample is not null)
                    {
                        var prices = await PosTicketPricing.GetAsync(db, sample.ShowtimeId, sample.FormatCode, sample.StartsAtUtc, ct);
                        var priceLines = prices.OrderBy(kv => kv.Value).Select(kv => $"• {kv.Key}: {kv.Value.ToString("N0", ViCulture)}đ/vé");
                        reply = $"Bảng giá vé tham khảo ({sample.FormatCode}):\n{string.Join("\n", priceLines)}";
                    }
                    else
                    {
                        reply = "Hiện chưa có suất chiếu mở bán để tra giá vé.";
                    }
                }
                else
                {
                    var prices = await PosTicketPricing.GetAsync(db, matchedSt.ShowtimeId, matchedSt.FormatCode, matchedSt.StartsAtUtc, ct);
                    int qty = ExtractFinalRequestedSeatCount(message, out _) ?? 1;
                    var priceLines = prices.OrderBy(kv => kv.Value).Select(kv =>
                        qty > 1
                            ? $"• {kv.Key}: {kv.Value.ToString("N0", ViCulture)}đ/vé → {qty} vé = {(kv.Value * qty).ToString("N0", ViCulture)}đ"
                            : $"• {kv.Key}: {kv.Value.ToString("N0", ViCulture)}đ/vé");
                    reply = $"Giá vé {matchedSt.Title} ({matchedSt.FormatCode}):\n{string.Join("\n", priceLines)}";
                }
            }
            else if (qNorm.Contains("con bao nhieu ghe") || qNorm.Contains("con ghe"))
            {
                var matchedMovies = upcomingShowtimes.Where(s =>
                    SignificantTitleWords(NormalizeSearch(s.Title)).Any(w => Regex.IsMatch(qNorm, $@"\b{Regex.Escape(w)}\b"))).ToList();
                var targetList = matchedMovies.Count > 0 ? matchedMovies : upcomingShowtimes.Take(4).ToList();
                reply = targetList.Count > 0
                    ? "Số ghế trống hiện tại:\n" + string.Join("\n", targetList.Take(5).Select(s =>
                    {
                        var local = new DateTimeOffset(s.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                        return $"• {s.Title} ({local:HH:mm dd/MM}, {s.AuditoriumName} · {s.FormatCode}): còn {Math.Max(0, s.TotalSeats - s.SoldOrHeld)}/{s.TotalSeats} ghế";
                    }))
                    : "Hiện chưa có suất chiếu mở bán.";
            }
            else if (qNorm.Contains("dang ky thanh vien") || qNorm.Contains("dang ky hoi vien") || qNorm.Contains("thu tuc"))
                reply = "Đăng ký thành viên tại quầy cần: Họ tên, Số điện thoại 10 chữ số (bắt đầu bằng 0) và xác nhận khách đồng ý điều khoản. Email, Ngày sinh, Giới tính là tùy chọn. Thành viên mới được tặng ngay 50 điểm chào mừng!";
            else if (qNorm.Contains("hoan ve") || qNorm.Contains("huy ve") || qNorm.Contains("quy dinh hoan"))
                reply = "Quy định hoàn/hủy vé: Nhân viên tạo yêu cầu hoàn ở mục Hóa đơn -> Quản lý duyệt -> Nhân viên xác nhận chi hoàn. Trường hợp quầy bán nhầm được miễn phí hoàn nếu gửi trong khung giờ cho phép.";
            else if (qNorm.Contains("diem") || qNorm.Contains("doi ") || qNorm.Contains("ve 2d") || qNorm.Contains("ve mien phi") || qNorm.Contains("mien phi") || qNorm.Contains("hoi vien"))
                reply = $"Có! Hội viên tích 1 điểm / {PosMemberPolicy.AmountPerPoint.ToString("N0", ViCulture)}đ tiền vé (Gold từ {PosMemberPolicy.GoldThreshold.ToString("N0", ViCulture)} điểm hạng nhân {PosMemberPolicy.GoldMultiplier:0.#}x, Diamond từ {PosMemberPolicy.DiamondThreshold.ToString("N0", ViCulture)} điểm hạng nhân {PosMemberPolicy.DiamondMultiplier:0.#}x). Trừ trực tiếp {PosMemberPolicy.PointsPerDiscount} điểm = {PosMemberPolicy.GetDiscount(PosMemberPolicy.PointsPerDiscount).ToString("N0", ViCulture)}đ ở màn Thanh toán. Vé 2D miễn phí: hội viên đổi quà trên Web (1.000 điểm) rồi tại quầy tick ô \"Dùng quyền vé 2D\" ở bước Thanh toán (áp dụng suất 2D). Danh mục đổi quà: {(string.IsNullOrEmpty(rewardSummary) ? "Vé 2D miễn phí (1.000 điểm)" : rewardSummary)}.";
            else if (asksConcession)
            {
                var stock = (await concessionService.GetCatalogAsync(employeeId, null, ct)).Where(p => p.AvailableQuantity > 0).ToList();
                var matched = stock.Where(p => qNorm.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(w => w.Length >= 3 && NormalizeSearch(p.Name).Contains(w))).ToList();
                var list = matched.Count > 0 ? matched : stock.Take(6).ToList();
                reply = list.Count > 0
                    ? "Bắp nước hiện còn hàng tại quầy:\n" + string.Join("\n", list.Select(p => $"• {p.Name} ({p.Price.ToString("N0", ViCulture)}đ · tồn {p.AvailableQuantity})"))
                    : "Hiện chưa có món bắp nước phù hợp còn hàng tại quầy.";
            }
            else if (asksShift)
                reply = shiftBlock;
            else if (qNorm.Contains("suat") || qNorm.Contains("lich chieu") || qNorm.Contains("phim"))
            {
                var matchedMovies = upcomingShowtimes.Where(s =>
                    SignificantTitleWords(NormalizeSearch(s.Title)).Any(w => Regex.IsMatch(qNorm, $@"\b{Regex.Escape(w)}\b"))).ToList();
                if (matchedMovies.Count == 0 && ExplicitMovieRegex().Match(message) is { Success: true } missingM)
                {
                    reply = $"Hiện không có suất chiếu đang mở bán cho phim \"{missingM.Groups[1].Value.Trim()}\".";
                }
                else
                {
                    var showList = (matchedMovies.Count > 0 ? matchedMovies : upcomingShowtimes).Take(4).Select(s =>
                    {
                        var local = new DateTimeOffset(s.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                        return $"• {s.Title} ({local:HH:mm dd/MM}, {s.AuditoriumName}) — còn {Math.Max(0, s.TotalSeats - s.SoldOrHeld)} ghế";
                    });
                    reply = upcomingShowtimes.Count > 0
                        ? "Các suất chiếu đang mở bán:\n" + string.Join("\n", showList)
                        : "Hiện chưa có suất chiếu nào mở bán.";
                }
            }
            else
            {
                reply = "Mình đang sẵn sàng hỗ trợ! Bạn có thể hỏi về suất chiếu, ca hiện tại, bắp nước tồn kho, quy định hoàn vé, tra SĐT hội viên / mã đơn, hoặc gõ lệnh đặt vé nhanh.";
            }
        }

        return new PosAiChatResult(reply.Trim(), poweredBy, actions.Take(3).ToArray());
    }

    private static bool IsNegationCommand(string rawMessage, string norm)
    {
        // P0.1: Check "đừng" STRICTLY on accented Vietnamese so "dùng", "đúng", "Dũng", "dừng" NEVER false-positive!
        if (Regex.IsMatch(rawMessage.ToLowerInvariant(), @"\bđừng\b"))
            return true;

        // AI-03: Distinguish order cancellation ("không mua vé", "không đặt nữa") from item negation ("không mua combo", "không lấy bắp")!
        return Regex.IsMatch(norm,
            @"\b(khong dat|khong can dat|khong muon\s+(?:dat|mua\s+ve|tao)|khong mua(?:\s+(?:ve|ghe|phim|nua)|\s*$)|khong can mua(?:\s+(?:ve|ghe|phim)|\s*$)|khong tao|khong can tao|khong dang ky|khoi dat|khoi tao|thoi khong|thoi bo di|bo don|huy don nhap|huy bo|roi huy|xong huy)\b");
    }

    private static bool IsItemNegationOnly(string norm) =>
        Regex.IsMatch(norm, @"\b(khong mua|khong can|khong lay|khong dung|bo|khoi)\s+(combo|cb|bap|nuoc|snack|bap nuoc|diem|diem thuong|voucher|uu dai)\b") &&
        !norm.Contains("ve") && !norm.Contains("ghe") && !norm.Contains("phim");

    private static bool IsInformationalQuestion(string norm) =>
        Regex.IsMatch(norm, @"\b(nhu the nao|huong dan|chi cach|lam the nao|quy trinh|can gi|thu tuc|lam sao|la gi|cach|quy dinh|co duoc|con khong|bao nhieu|liet ke|lich chieu|gia ve|co suat nao)\b");

    private static string NormalizePhone(string raw)
    {
        string digits = new string(raw.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("84") && digits.Length == 11)
            digits = "0" + digits[2..];
        return digits;
    }

    private static string MaskPhone(string phone) =>
        phone.Length == 10 ? $"{phone[..3]}***{phone[^4..]}" : phone;

    private static bool TryParseCashAmount(string message, out decimal amount, out string? error)
    {
        amount = 0;
        error = null;

        const string MoneyAtom = @"(?:\d+(?:[.,]\d+)?\s*(?:tỷ|ty|tỉ|ti|triệu|trieu|tr|k|nghìn|nghin|ngàn|ngan)\b|\d+\s*(?:trăm|tram)\s*(?:nghìn|nghin|ngàn|ngan)\b|\d{1,3}(?:[\s.,]\d{3})+(?:\s*(?:đ|d|vnd))?\b|\d+\s*(?:đ|d|vnd)\b)";

        // P0.3: Strip shift/terminal labels ("ca 2", "quầy 1")
        string cleaned = Regex.Replace(message, @"\b(?:ca|quầy|quay|pos)\s*\d+\b", " ", RegexOptions.IgnoreCase);

        // P0.3: Strip non-money counts ("2 hóa đơn", "5 tờ", "3 vé", "4 ghế", "2 suất")
        cleaned = Regex.Replace(cleaned,
            @"\b\d+\s*(?:hóa\s+đơn|hoa\s+don|đơn|don|tờ|to|vé|ve|ghế|ghe|suất|suat|khách|khach|món|mon|mệnh\s+giá|menh\s+gia)\b",
            " ", RegexOptions.IgnoreCase);

        // P0.3: Strip non-cash transfer / VNPAY / QR / card amounts (both "<amount> chuyển khoản" and "chuyển khoản <amount>")
        cleaned = Regex.Replace(cleaned,
            $@"{MoneyAtom}\s*(?:chuyển\s+khoản|chuyen\s+khoan|vnpay|qr|ck|ngân\s+hàng|ngan\s+hang|quẹt\s+thẻ|quet\s+the|thẻ|the)\b",
            " ", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned,
            $@"\b(?:chuyển\s+khoản|chuyen\s+khoan|vnpay|qr|ck|ngân\s+hàng|ngan\s+hang|quẹt\s+thẻ|quet\s+the|thẻ|the)\s*(?:là|la|:)?\s*{MoneyAtom}",
            " ", RegexOptions.IgnoreCase);

        // Reject negative cash explicitly (e.g. "-500k", "-500000")
        if (Regex.IsMatch(cleaned, @"(?<![\d\p{L}])-\s*\d"))
        {
            error = "Số tiền thực đếm không được âm. Vui lòng nhập số tiền hợp lệ (>= 0đ).";
            return false;
        }

        // Match remaining cash expressions and take the LAST one (handles self-correction: "500k, à nhầm 450k" -> 450k!)
        // Supports: "1 tỷ", "0,5 triệu", "5 trăm nghìn", "500k", "500 000", "500.000đ"
        var matches = Regex.Matches(cleaned,
            @"(\d+(?:[.,]\d+)?)\s*(tỷ|ty|tỉ|ti)\b|(\d+(?:[.,]\d+)?)\s*(triệu|trieu|tr)\b|(\d+)\s*(?:trăm|tram)\s*(?:nghìn|nghin|ngàn|ngan)\b|(\d+(?:[.,]\d+)?)\s*(k|nghìn|nghin|ngàn|ngan)\b|(\d{1,3}(?:[\s.,]\d{3})+|\d+)(?:\s*(?:đ|d|vnd))?\b",
            RegexOptions.IgnoreCase);
        if (matches.Count == 0)
            return false;

        var match = matches[^1];
        try
        {
            checked
            {
                if (match.Groups[1].Success) // tỷ
                {
                    string numStr = match.Groups[1].Value.Replace(',', '.');
                    if (!decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal val) || val > 1m)
                    {
                        error = "Số tiền thực đếm vượt quá giới hạn hợp lệ (tối đa 1 tỷ đồng).";
                        return false;
                    }
                    amount = Math.Round(val * 1_000_000_000m, 0);
                }
                else if (match.Groups[3].Success) // triệu
                {
                    string numStr = match.Groups[3].Value.Replace(',', '.');
                    if (!decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal val) || val > 1000m)
                    {
                        error = "Số tiền thực đếm vượt quá giới hạn hợp lệ (tối đa 1 tỷ đồng).";
                        return false;
                    }
                    amount = Math.Round(val * 1_000_000m, 0);
                }
                else if (match.Groups[5].Success) // trăm nghìn
                {
                    if (!decimal.TryParse(match.Groups[5].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal val) || val > 10_000m)
                    {
                        error = "Số tiền thực đếm vượt quá giới hạn hợp lệ (tối đa 1 tỷ đồng).";
                        return false;
                    }
                    amount = val * 100_000m;
                }
                else if (match.Groups[6].Success) // k / nghìn
                {
                    string numStr = match.Groups[6].Value.Replace(',', '.');
                    if (!decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal val) || val > 1_000_000m)
                    {
                        error = "Số tiền thực đếm vượt quá giới hạn hợp lệ (tối đa 1 tỷ đồng).";
                        return false;
                    }
                    amount = Math.Round(val * 1_000m, 0);
                }
                else
                {
                    string rawDigits = Regex.Replace(match.Groups[8].Value, @"[\s.,]", "");
                    if (rawDigits.Length > 12 || !decimal.TryParse(rawDigits, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal val) || val > 1_000_000_000m)
                    {
                        error = "Số tiền thực đếm vượt quá giới hạn hợp lệ (tối đa 1 tỷ đồng).";
                        return false;
                    }
                    amount = val;
                }
            }
            return true;
        }
        catch (OverflowException)
        {
            error = "Số tiền thực đếm vượt quá giới hạn hợp lệ (tối đa 1 tỷ đồng).";
            return false;
        }
    }

    private async Task<PosAiChatResult?> TryHandleUnifiedAgentCommandAsync(
        int employeeId,
        string message,
        List<PosAiChatHistoryItem>? history,
        PosAiScreenContext? screenContext,
        CancellationToken ct)
    {
        string norm = NormalizeSearch(message);

        // Guard 0: Negation -> NEVER trigger booking or member creation AND clear active booking draft (Scenario 4)!
        if (IsNegationCommand(message, norm))
        {
            ActiveDrafts.TryRemove(employeeId, out _);
            LastAskedMovies.TryRemove(employeeId, out _);
            PendingClarifications.TryRemove(employeeId, out _);
            PendingMovieChoices.TryRemove(employeeId, out _);
            return new("Đã rõ, mình sẽ không thực hiện thao tác đó. Bạn cần hỗ trợ gì khác cứ nhắn nhé!", "Bé Bắp Agent", []);
        }

        // Guard 0.5 (AI-03 & H45): Item-level negation ("không mua combo", "không dùng điểm") keeps the ticket draft intact!
        if (IsItemNegationOnly(norm))
        {
            bool isPointsOnly = norm.Contains("diem") || norm.Contains("voucher") || norm.Contains("uu dai");
            string itemLabel = isPointsOnly ? "dùng điểm thưởng/ưu đãi" : "bắp nước/combo";
            var draft = GetFreshDraft(employeeId);
            if (draft is not null)
            {
                var updated = isPointsOnly
                    ? draft with { UpdatedAtUtc = DateTime.UtcNow }
                    : draft with { EstimatedProductTotal = 0m, UpdatedAtUtc = DateTime.UtcNow };
                ActiveDrafts[employeeId] = updated;
                return new(
                    $"Đã ghi nhận không {itemLabel} và vẫn giữ nguyên đơn nháp {updated.MovieTitle} ({updated.ShowTimeText} {updated.ShowDate:dd/MM}, {updated.SeatCount} ghế [{string.Join(", ", updated.SelectedSeats)}], tạm tính {updated.EstimatedTicketTotal.ToString("N0", ViCulture)}đ).",
                    "Bé Bắp Memory",
                    []);
            }
            return new($"Đã rõ, không {itemLabel}.", "Bé Bắp Agent", []);
        }

        // Guard 1: Informational question -> route to Q&A, EXCEPT asking total price of active draft (Scenario 2)!
        bool isInfoQuestion = IsInformationalQuestion(norm);
        if (isInfoQuestion &&
            Regex.IsMatch(norm, @"\b(het bao nhieu|tong bao nhieu|tong tien|bao nhieu tien|gia bao nhieu)\b") &&
            !norm.Contains("phim ") && !norm.Contains("gia ve") && !norm.Contains("diem"))
        {
            var activeDraft = GetFreshDraft(employeeId);
            if (activeDraft is not null)
            {
                decimal grandTotal = activeDraft.EstimatedTicketTotal + activeDraft.EstimatedProductTotal;
                string prodLine = activeDraft.EstimatedProductTotal > 0
                    ? $"\n• Bắp nước: {activeDraft.EstimatedProductTotal.ToString("N0", ViCulture)}đ"
                    : string.Empty;
                return new(
                    $"Tạm tính đơn nháp hiện tại ({activeDraft.MovieTitle} · {activeDraft.ShowTimeText} {activeDraft.ShowDate:dd/MM} · {activeDraft.FormatCode} · {activeDraft.SeatCount} ghế [{string.Join(", ", activeDraft.SelectedSeats)}]):\n" +
                    $"• Tiền vé: {activeDraft.EstimatedTicketTotal.ToString("N0", ViCulture)}đ{prodLine}\n" +
                    $"• Tổng cộng: {grandTotal.ToString("N0", ViCulture)}đ",
                    "Bé Bắp Memory",
                    []);
            }
        }

        // TOOL 1: Đăng ký / Điền nhanh thành viên ngay từ Box Chat (chỉ khi KHÔNG phải câu hỏi thủ tục!)
        if (!isInfoQuestion && (norm.Contains("dang ky thanh vien") || norm.Contains("dang ky hoi vien") ||
            norm.Contains("dien nhanh thanh vien") || norm.Contains("tao thanh vien") ||
            norm.Contains("tao hoi vien")))
        {
            string payloadText = Regex.Replace(message,
                @"^(?:giúp\s+mình\s+|giup\s+minh\s+|hãy\s+|hay\s+|làm\s+ơn\s+)?(?:đăng\s+ký|dang\s+ky|điền\s+nhanh|dien\s+nhanh|tạo|tao)\s+(?:thành\s+viên|thanh\s+vien|hội\s+viên|hoi\s+vien)\s*:?\s*",
                string.Empty, RegexOptions.IgnoreCase).Trim();
            if (string.IsNullOrWhiteSpace(payloadText))
            {
                return new(
                    "Bạn gửi 1 dòng thông tin khách (VD: \"Đăng ký thành viên: Nguyễn Văn Minh, 0900000001, minh@gmail.com, 15/08/2000, Nam\") để mình tách và điền sẵn form giúp nhé!",
                    "Bé Bắp Agent",
                    [new("Mở mục Thành viên", "OpenMembers")]);
            }

            var parsed = await ParseMemberAsync(new PosAiParseMemberRequest(payloadText), ct);
            if (!parsed.Success)
            {
                return new(parsed.Message ?? "Thông tin thành viên chưa hợp lệ.", parsed.PoweredBy, []);
            }

            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(parsed.FullName)) parts.Add($"Họ tên: {parsed.FullName}");
            if (!string.IsNullOrWhiteSpace(parsed.Phone)) parts.Add($"SĐT: {parsed.Phone}");
            if (!string.IsNullOrWhiteSpace(parsed.Email)) parts.Add($"Email: {parsed.Email}");
            if (parsed.BirthDate is DateOnly dob) parts.Add($"Ngày sinh: {dob:dd/MM/yyyy}");
            if (!string.IsNullOrWhiteSpace(parsed.Gender))
                parts.Add($"Giới tính: {(parsed.Gender == "Male" ? "Nam" : parsed.Gender == "Female" ? "Nữ" : "Khác")}");

            // WYSIWYG: serialize exact parsed result JSON so clicking Apply NEVER re-parses!
            string serializedMember = JsonSerializer.Serialize(parsed);
            return new(
                $"Đã tách xong hồ sơ thành viên:\n• {string.Join("\n• ", parts)}\nBấm nút bên dưới để mình mở form và điền sẵn giúp bạn kiểm tra trước khi lưu!",
                parsed.PoweredBy,
                [new("Mở & Điền form Thành viên", "ApplyMemberFill", serializedMember)]);
        }

        // TOOL 2: Soi lệch tiền mặt ca hiện tại ngay từ Box Chat (overflow-safe, negative-safe, handles "ca 2", "0,5 triệu", "500 000")
        if (norm.Contains("soi lech") || norm.Contains("kiem tra lech") || norm.Contains("lech ca") || norm.Contains("lech tien"))
        {
            bool parsedCash = TryParseCashAmount(message, out decimal counted, out string? cashError);
            if (!string.IsNullOrWhiteSpace(cashError))
                return new(cashError, "POS Validation", []);

            if (parsedCash)
            {
                int? openShiftId = await db.Shifts.AsNoTracking()
                    .Where(s => s.EmployeeUserId == employeeId && s.Status == "Open")
                    .Select(s => (int?)s.ShiftId)
                    .FirstOrDefaultAsync(ct);
                if (openShiftId is null)
                {
                    return new("Bạn hiện chưa có ca làm việc đang mở để soi lệch tiền mặt.", "Bé Bắp Agent",
                        [new("Mở Quản lý ca", "OpenShifts")]);
                }

                var varRes = await AnalyzeShiftVarianceAsync(employeeId, new PosAiShiftVarianceRequest(openShiftId.Value, counted), ct);
                string suspectedLine = varRes.SuspectedOrderCodes.Count > 0
                    ? $"\nHóa đơn cần rà lại: {string.Join(", ", varRes.SuspectedOrderCodes)}"
                    : string.Empty;
                string noteLine = varRes.Variance != 0 && !string.IsNullOrWhiteSpace(varRes.SuggestedNote)
                    ? $"\nMẫu giải trình gợi ý: \"{varRes.SuggestedNote}\""
                    : string.Empty;

                return new(
                    $"{varRes.Analysis}{suspectedLine}{noteLine}",
                    varRes.PoweredBy,
                    [new("Mở Quản lý ca", "OpenShifts")]);
            }
        }

        // TOOL 3: Soạn lý do hoàn vé / hoàn tác soát vé ngay từ Box Chat (hỗ trợ cả không dấu!)
        if (norm.StartsWith("soan ly do") || norm.Contains("soan ghi chu hoan") || norm.Contains("soan ly do hoan"))
        {
            bool isUndo = norm.Contains("soat ve") || norm.Contains("hoan tac");
            string shortInput = Regex.Replace(message,
                @"^(?:giúp\s+mình\s+|giup\s+minh\s+)?(?:soạn|soan)\s+(?:lý\s+do|ly\s+do|ghi\s+chú|ghi\s+chu)\s*(?:hoàn\s+vé|hoan\s+ve|hủy\s+vé|huy\s+ve|hoàn\s+tác\s+soát\s+vé|hoan\s+tac\s+soat\s+ve|hoàn\s+tác|hoan\s+tac)?\s*:?\s*",
                string.Empty, RegexOptions.IgnoreCase).Trim();
            var draft = await DraftNoteAsync(employeeId, new PosAiDraftNoteRequest(
                isUndo ? "UndoCheckIn" : "Refund",
                shortInput,
                screenContext?.OrderCode), ct);
            return new(
                draft.Success ? $"Mẫu lý do chuẩn cho bạn:\n\"{draft.DraftedNote}\"" : draft.DraftedNote,
                draft.PoweredBy,
                [new(isUndo ? "Mở Soát vé" : "Mở Hóa đơn & Hủy vé", isUndo ? "OpenCheckIn" : "OpenOrders")]);
        }

        // TOOL 4: Pending Movie Choice (BUG-08) + Pending Clarification (BUG-01..03) + Unified Stateful Draft Modifications (BUG-04..07) + Direct Quick-Order
        bool hasExplicitMovieInMsg = ExplicitMovieRegex().IsMatch(message);
        var timeModMatch = Regex.Match(message, @"(?<!\d)(\d{1,2})\s*(?:h|giờ|gio|:)\s*(\d{2})?(?!\d)", RegexOptions.IgnoreCase);
        ExtractSeatConstraints(message, out var msgReqCodes, out _, out var msgExCodes, out _);

        string effectiveBookingPrompt = message;
        bool resolvedFromPending = false;

        // BUG-08, BUG-09, BUG-10, BUG-11: Resolve Pending Movie Disambiguation FIRST
        // Supports negation ("Không phải Coco", "Không phải Coco, Avatar") AND extra modifiers ("Coco 4 vé", "Coco 3D", "Chọn Coco ngày kia")!
        if (!isInfoQuestion && GetFreshPendingMovieChoice(employeeId) is { } movieChoice)
        {
            var otherWords = SignificantTitleWords(NormalizeSearch(movieChoice.OtherMovieTitle));
            var draftWords = SignificantTitleWords(NormalizeSearch(movieChoice.DraftMovieTitle));
            string otherPattern = string.Join("|", otherWords.Select(Regex.Escape));
            string draftPattern = string.Join("|", draftWords.Select(Regex.Escape));

            string normForChoice = Regex.Replace(norm, @"\b(?:ngay\s+kia|ngay\s+mai|hom\s+nay|hom\s+qua|ngay\s+\d{1,2}[/\-]\d{1,2}(?:[/\-]\d{4})?)\b", " ");
            bool negatesOther = !string.IsNullOrEmpty(otherPattern) &&
                Regex.IsMatch(normForChoice, $@"\b(?:khong phai|khong chon|khong lay|bo|tru)\s+(?:phim\s+)?(?:{otherPattern})\b");
            bool negatesDraft = !string.IsNullOrEmpty(draftPattern) &&
                Regex.IsMatch(normForChoice, $@"\b(?:khong phai|khong chon|khong lay|bo|tru)\s+(?:phim\s+)?(?:{draftPattern})\b");

            bool matchesOther = !negatesOther && otherWords.Any(w => Regex.IsMatch(normForChoice, $@"\b{Regex.Escape(w)}\b"));
            bool matchesDraft = !negatesDraft && draftWords.Any(w => Regex.IsMatch(normForChoice, $@"\b{Regex.Escape(w)}\b"));

            if (negatesOther && !matchesDraft)
            {
                // BUG-10: "Không phải Coco" -> NEVER pick Coco! Ask confirmation to keep DraftMovieTitle or pick another.
                PendingMovieChoices.TryRemove(employeeId, out _);
                return new(
                    $"Đã rõ, không chọn phim {movieChoice.OtherMovieTitle}. Bạn muốn tiếp tục sửa đơn {movieChoice.DraftMovieTitle} hay đặt phim khác?",
                    "Bé Bắp Memory",
                    []);
            }
            if (matchesOther && !matchesDraft)
            {
                // BUG-16: Reject decimal seat count (e.g. "Coco 1,5 vé") instead of silently falling back!
                if (Regex.Match(message, @"(?<!\d)(\d+[.,]\d+)\s*(?:vé|ve|ghế|ghe|người|nguoi|khách|khach)\b", RegexOptions.IgnoreCase) is { Success: true } decReply)
                    return new($"Số lượng vé \"{decReply.Groups[1].Value}\" phải là số nguyên (từ 1 đến 8 ghế).", "POS Validation", []);

                PendingMovieChoices.TryRemove(employeeId, out _);
                // BUG-09 & BUG-11: Preserve new count, format, date, time, seat type from user's confirmation reply!
                int reqCnt = ExtractFinalRequestedSeatCount(message, out _)
                    ?? ExtractFinalRequestedSeatCount(movieChoice.PendingModificationMessage, out _)
                    ?? GetFreshDraft(employeeId)?.SeatCount ?? 2;

                string replyFmtPart = norm.Contains("3d") ? " 3D" : norm.Contains("2d") ? " 2D" : string.Empty;
                string replySeatTypePart = norm.Contains("vip") ? " ghế VIP"
                    : (norm.Contains("sweetbox") || norm.Contains("ghe doi")) ? " ghế đôi" : string.Empty;
                string replyTimePart = string.Empty;
                if (timeModMatch.Success && int.TryParse(timeModMatch.Groups[1].Value, out int rh))
                {
                    int rm = timeModMatch.Groups[2].Success && int.TryParse(timeModMatch.Groups[2].Value, out int rpm) ? rpm : 0;
                    if (rh is < 0 or > 23 || rm is < 0 or > 59)
                        return new($"Giờ chiếu \"{timeModMatch.Value.Trim()}\" không hợp lệ. Vui lòng nhập khung giờ từ 00:00 đến 23:59.", "POS Validation", []);
                    replyTimePart = $" {rh:00}:{rm:00}";
                }
                string replyDatePart = string.Empty;
                if (Regex.IsMatch(norm, @"\b(hom qua|hom nay|ngay mai|mai|ngay kia|mot)\b") ||
                    Regex.IsMatch(message, @"\b\d{1,2}[/\-]\d{1,2}(?:[/\-]\d{4})?\b"))
                {
                    DateTime nowUtcReply = DateTime.UtcNow;
                    DateOnly todayLocalReply = DateOnly.FromDateTime(new DateTimeOffset(nowUtcReply, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DateTime);
                    string? dErr = ValidateQuickOrderPrompt(message, todayLocalReply, nowUtcReply, out var rDate, out _, out _);
                    if (!string.IsNullOrWhiteSpace(dErr))
                        return new(dErr, "POS Validation", []);
                    if (rDate is DateOnly rd)
                        replyDatePart = $" ngày {rd:dd/MM/yyyy}";
                }

                effectiveBookingPrompt = $"{reqCnt} vé{replySeatTypePart} phim {movieChoice.OtherMovieTitle}{replyDatePart}{replyTimePart}{replyFmtPart}";
                resolvedFromPending = true;
            }
            else if (matchesDraft && !matchesOther)
            {
                PendingMovieChoices.TryRemove(employeeId, out _);
                LastAskedMovies.TryRemove(employeeId, out _);
                // Re-apply the saved modification (or user's new count/format if provided) directly onto the existing draft
                bool hasNewReplyCount = ExtractFinalRequestedSeatCount(message, out _).HasValue;
                message = hasNewReplyCount ? message : movieChoice.PendingModificationMessage;
                norm = NormalizeSearch(message);
                hasExplicitMovieInMsg = ExplicitMovieRegex().IsMatch(message);
                timeModMatch = Regex.Match(message, @"(?<!\d)(\d{1,2})\s*(?:h|giờ|gio|:)\s*(\d{2})?(?!\d)", RegexOptions.IgnoreCase);
                ExtractSeatConstraints(message, out msgReqCodes, out _, out msgExCodes, out _);
            }
        }

        // BUG-12: Distinguish cancelling a PAID order/ticket ("hủy 1 vé đã thanh toán / đã trả tiền / đã in / đơn POS-...") from reducing a booking draft!
        bool mentionsPaidOrderCancel = norm.Contains("huy") &&
            (norm.Contains("da thanh toan") || norm.Contains("da tra tien") || norm.Contains("da thu tien") ||
             norm.Contains("da in") || norm.Contains("da xuat") || norm.Contains("hoa don") ||
             norm.Contains("don ") || OrderCodeRegex().IsMatch(message));
        if (mentionsPaidOrderCancel)
        {
            if (OrderCodeRegex().IsMatch(message))
                return null; // Let ChatAsync look up the exact OrderCode and show OpenOrders button!
            return new(
                "Để hủy vé đã thanh toán, vui lòng nhập mã hóa đơn (VD: POS-...) hoặc mở mục Hóa đơn & Hủy vé để tạo yêu cầu hoàn tiền gửi Quản lý duyệt. Đơn nháp hiện tại (nếu có) vẫn được giữ nguyên.",
                "Bé Bắp Agent",
                [new("Mở Hóa đơn & Hủy vé", "OpenOrders")]);
        }

        bool isSetCountMod = !isInfoQuestion && !hasExplicitMovieInMsg &&
            Regex.IsMatch(norm, @"\b(doi thanh|sua thanh|chuyen thanh|tang len|giam xuong|lay thanh)\b") &&
            (norm.Contains("ve") || norm.Contains("ghe") || norm.Contains("vip") || norm.Contains("doi") || norm.Contains("sweetbox"));
        bool isRelativeAddMod = !isInfoQuestion && !hasExplicitMovieInMsg &&
            Regex.IsMatch(norm, @"\b(them|cong them)\s+(\d+|mot|hai|ba|bon|tu|nam|sau|bay|tam)\s*(?:ve|ghe)\b");
        bool isRelativeSubMod = !isInfoQuestion && !hasExplicitMovieInMsg && !mentionsPaidOrderCancel &&
            Regex.IsMatch(norm, @"\b(bot|giam|bo bot|huy)\s+(\d+|mot|hai|ba|bon|tu|nam|sau|bay|tam)\s*(?:ve|ghe)\b");
        bool isTimeChangeMod = !isInfoQuestion && !hasExplicitMovieInMsg &&
            Regex.IsMatch(norm, @"\b(doi sang|chuyen sang|doi gio|sang suat|doi lai|chuyen lai|ve lai)\b") &&
            timeModMatch.Success;
        bool isFormatChangeMod = !isInfoQuestion && !hasExplicitMovieInMsg &&
            Regex.IsMatch(norm, @"\b(doi sang|chuyen sang|doi thanh|doi lai|chuyen lai|ve lai)\s+(?:suat\s+)?(2d|3d)\b");
        bool hasDateMentionInMsg = Regex.IsMatch(norm, @"\b(hom qua|hom nay|ngay mai|mai|ngay kia|mot)\b") ||
            Regex.IsMatch(message, @"\b\d{1,2}[/\-]\d{1,2}(?:[/\-]\d{4})?\b");
        bool isDateChangeMod = !isInfoQuestion && !hasExplicitMovieInMsg && hasDateMentionInMsg &&
            Regex.IsMatch(norm, @"\b(doi sang|chuyen sang|doi ngay|sang ngay|doi thanh|chuyen thanh|doi lai|chuyen lai)\b");
        // BUG-15: Support "đổi lại phim Avatar" / "chuyển lại phim Avatar"
        bool isMovieSwitchMod = !isInfoQuestion && hasExplicitMovieInMsg &&
            Regex.IsMatch(norm, @"\b(chuyen sang|doi sang|doi qua|chuyen qua|doi lai|chuyen lai|ve lai)\s+phim\b");
        string? implicitSwitchMovieTitle = null;
        // BUG-14: Support movie switch WITHOUT the word "phim" (e.g. "đổi sang Coco 4 vé ngày kia") when a draft is active!
        if (!resolvedFromPending && !isInfoQuestion && !isMovieSwitchMod &&
            Regex.IsMatch(norm, @"\b(chuyen sang|doi sang|doi qua|chuyen qua|doi lai|chuyen lai|ve lai)\b") &&
            GetFreshDraft(employeeId) is { } activeForSwitch)
        {
            var activeMovieTitles = await db.Movies.AsNoTracking()
                .Select(m => m.Title)
                .ToListAsync(ct);
            string normForSwitch = Regex.Replace(norm,
                @"\b(?:chuyen\s+sang|doi\s+sang|doi\s+qua|chuyen\s+qua|doi\s+lai|chuyen\s+lai|ve\s+lai|ngay\s+kia|ngay\s+mai|hom\s+nay|hom\s+qua|ngay\s+\d{1,2}[/\-]\d{1,2}(?:[/\-]\d{4})?|\d+\s*(?:ve|ghe)|2d|3d)\b",
                " ");
            var matchedSwitchMovie = activeMovieTitles
                .Where(t => !t.Equals(activeForSwitch.MovieTitle, StringComparison.OrdinalIgnoreCase))
                .Select(t => new
                {
                    Title = t,
                    MatchedLen = SignificantTitleWords(NormalizeSearch(t))
                        .Where(w => Regex.IsMatch(normForSwitch, $@"\b{Regex.Escape(w)}\b"))
                        .Sum(w => w.Length)
                })
                .Where(x => x.MatchedLen > 0)
                .OrderByDescending(x => x.MatchedLen)
                .Select(x => x.Title)
                .FirstOrDefault();
            if (matchedSwitchMovie is not null)
            {
                isMovieSwitchMod = true;
                implicitSwitchMovieTitle = matchedSwitchMovie;
            }
        }
        bool isSeatOnlyMod = !isInfoQuestion && !hasExplicitMovieInMsg &&
            (msgReqCodes.Count > 0 || msgExCodes.Count > 0) &&
            !norm.Contains("ve") && !norm.Contains("dat ") && !norm.Contains("mua ");

        // BUG-01, BUG-02, BUG-03: Resolve Pending Clarification FIRST BEFORE touching old ActiveDrafts!
        if (!resolvedFromPending && !isInfoQuestion && !hasExplicitMovieInMsg && GetFreshPendingClarification(employeeId) is { } pending)
        {
            ExtractSeatConstraints(pending.OriginalPrompt, out var pendingReqCodes, out _, out _, out _);

            int? replyCount = ExtractFinalRequestedSeatCount(message, out _);
            // Parse standalone number words inside "lấy cả hai" / "lấy cả ba" / "lấy cả bốn" so "lấy cả hai" = 2 (NOT 3!)
            if (replyCount is null && Regex.Match(norm, @"\b(?:lay\s+)?ca\s+(hai|ba|bon|tu|nam|sau|bay|tam|\d+)\b") is { Success: true } caNumMatch)
            {
                replyCount = caNumMatch.Groups[1].Value switch
                {
                    "hai" => 2, "ba" => 3, "bon" or "tu" => 4, "nam" => 5, "sau" => 6, "bay" => 7, "tam" => 8,
                    var digits when int.TryParse(digits, out int n) => n,
                    _ => null
                };
            }

            bool saysTakeAllExplicit = Regex.IsMatch(norm, @"\b(lay het|lay tat ca|chon het|giu het|tat ca)\b");
            bool saysDropSeat = msgExCodes.Count > 0;
            bool saysPickSeats = msgReqCodes.Count > 0;
            bool saysKeepType = norm.Contains("giu ") && (norm.Contains("ghe") || norm.Contains("thuong"));
            bool saysSwitchType = norm.Contains("vip") || norm.Contains("sweetbox") || norm.Contains("ghe doi");

            bool isClarifyReply = isSetCountMod || replyCount.HasValue || saysTakeAllExplicit || saysDropSeat || saysPickSeats || saysKeepType || saysSwitchType;
            if (isClarifyReply)
            {
                string resolved = pending.OriginalPrompt;

                if (saysDropSeat && pendingReqCodes.Count > 0)
                {
                    // BUG-02 (T05): Reject dropping a seat not in the pending list instead of silently looping!
                    var matchedDrops = msgExCodes.Where(c => pendingReqCodes.Contains(c, StringComparer.OrdinalIgnoreCase)).ToList();
                    if (matchedDrops.Count == 0)
                    {
                        return new(
                            $"Ghế {string.Join(", ", msgExCodes)} không nằm trong danh sách đang xét ({string.Join(", ", pendingReqCodes)}). Bạn muốn bỏ hay chọn ghế nào trong {string.Join(", ", pendingReqCodes)}?",
                            "Bé Bắp Memory",
                            []);
                    }

                    // H31 & H37: Remove dropped seats from pending list & keep remaining on the pending movie!
                    var remaining = pendingReqCodes.Where(c => !msgExCodes.Contains(c)).ToList();
                    PendingClarifications.TryRemove(employeeId, out _);
                    resolved = Regex.Replace(resolved, @"\b(?:ghế|ghe)\s+(?:[A-Z]\d{1,2}[\s,]*)+", " ", RegexOptions.IgnoreCase);
                    if (remaining.Count > 0)
                        resolved = $"{resolved.Trim()} ghế {string.Join(" ", remaining)}";
                    else
                        resolved = $"{resolved.Trim()} không lấy ghế {string.Join(" ", msgExCodes)}";

                    effectiveBookingPrompt = Regex.Replace(resolved, @"\s+", " ").Trim();
                    resolvedFromPending = true;
                }
                else if (saysPickSeats && pendingReqCodes.Count > 0)
                {
                    // BUG-01 (T08, T09) & BUG-02 (T01, T03, T04) & H34:
                    // User explicitly chose/kept a subset of seats (e.g. "chọn A01 A02", "giữ A2 A3", "giữ A1 A2") -> replace seat list on PENDING movie!
                    PendingClarifications.TryRemove(employeeId, out _);
                    resolved = Regex.Replace(resolved, @"\b(?:ghế|ghe)\s+(?:[A-Z]\d{1,2}[\s,]*)+", " ", RegexOptions.IgnoreCase);
                    if (norm.Contains("giu "))
                        resolved = Regex.Replace(resolved, @"\b(?:ghế\s+)?(?:vip|sweetbox|ghế\s+đôi|ghe\s+doi)\b", " ", RegexOptions.IgnoreCase);
                    resolved = $"{resolved.Trim()} ghế {string.Join(" ", msgReqCodes)}";
                    effectiveBookingPrompt = Regex.Replace(resolved, @"\s+", " ").Trim();
                    resolvedFromPending = true;
                }
                else if (saysTakeAllExplicit && pendingReqCodes.Count > 0)
                {
                    PendingClarifications.TryRemove(employeeId, out _);
                    resolved = Regex.Replace(resolved, @"\b\d+\s*(?:vé|ve|ghế|ghe)\b", $"{pendingReqCodes.Count} vé", RegexOptions.IgnoreCase);
                    effectiveBookingPrompt = Regex.Replace(resolved, @"\s+", " ").Trim();
                    resolvedFromPending = true;
                }
                else if (replyCount is int rc)
                {
                    // BUG-03 (T07) & H30: "lấy cả hai" or "giữ 2 vé" when 3 seats were specified -> ask which 2 seats to keep!
                    if (pendingReqCodes.Count > rc)
                    {
                        return new(
                            $"Bạn muốn giữ {rc} ghế nào trong {string.Join(", ", pendingReqCodes)}? (VD: \"bỏ {pendingReqCodes[^1]}\" hoặc \"chọn {string.Join(" ", pendingReqCodes.Take(rc))}\")",
                            "Bé Bắp Memory",
                            []);
                    }

                    PendingClarifications.TryRemove(employeeId, out _);
                    resolved = Regex.Replace(resolved, @"\b\d+\s*(?:vé|ve|ghế|ghe)\b", $"{rc} vé", RegexOptions.IgnoreCase);
                    if (pendingReqCodes.Count > 0 && rc != pendingReqCodes.Count)
                    {
                        resolved = Regex.Replace(resolved, @"\b(?:ghế|ghe)\s+(?:[A-Z]\d{1,2}[\s,]*)+", " ", RegexOptions.IgnoreCase);
                    }
                    effectiveBookingPrompt = Regex.Replace(resolved, @"\s+", " ").Trim();
                    resolvedFromPending = true;
                }
                else if (saysKeepType)
                {
                    PendingClarifications.TryRemove(employeeId, out _);
                    resolved = Regex.Replace(resolved, @"\b(?:ghế\s+)?(?:vip|sweetbox|ghế\s+đôi|ghe\s+doi)\b", " ", RegexOptions.IgnoreCase);
                    effectiveBookingPrompt = Regex.Replace(resolved, @"\s+", " ").Trim();
                    resolvedFromPending = true;
                }
                else if (saysSwitchType)
                {
                    PendingClarifications.TryRemove(employeeId, out _);
                    resolved = Regex.Replace(resolved, @"\b(?:ghế|ghe)\s+(?:[A-Z]\d{1,2}[\s,]*)+", " ", RegexOptions.IgnoreCase);
                    effectiveBookingPrompt = Regex.Replace(resolved, @"\s+", " ").Trim();
                    resolvedFromPending = true;
                }
            }
        }

        bool isDraftModification = !resolvedFromPending &&
            (isSetCountMod || isRelativeAddMod || isRelativeSubMod || isTimeChangeMod || isFormatChangeMod || isDateChangeMod || isMovieSwitchMod || isSeatOnlyMod);

        if (isDraftModification)
        {
            var draft = GetFreshDraft(employeeId);
            if (draft is null)
            {
                // BUG-06: "hủy 1 vé" when no draft exists -> guide to refund/orders instead of searching movie "huy"
                if (isRelativeSubMod && norm.Contains("huy"))
                    return new("Hiện chưa có đơn nháp đang mở. Nếu bạn muốn hủy vé đã thanh toán, vui lòng nhập mã hóa đơn (VD: POS-...) hoặc mở mục Hóa đơn & Hủy vé.", "Bé Bắp Agent", [new("Mở Hóa đơn & Hủy vé", "OpenOrders")]);

                // Scenario 4: Cancelled or no active draft -> NEVER resurrect old cancelled order!
                return new("Hiện chưa có đơn nháp nào đang mở để chỉnh sửa. Bạn muốn đặt vé phim nào?", "Bé Bắp Memory", []);
            }

            // Scenario 6 + BUG-08: User asked about another movie in between -> save PendingMovieChoice and ask disambiguation!
            if (!isMovieSwitchMod)
            {
                string? lastAsked = GetFreshLastAskedMovie(employeeId);
                if (!string.IsNullOrWhiteSpace(lastAsked) &&
                    !lastAsked.Equals(draft.MovieTitle, StringComparison.OrdinalIgnoreCase))
                {
                    LastAskedMovies.TryRemove(employeeId, out _);
                    PendingMovieChoices[employeeId] = new PosAiPendingMovieChoice(draft.MovieTitle, lastAsked, message, DateTime.UtcNow);
                    return new(
                        $"Bạn đang có đơn nháp phim {draft.MovieTitle} ({draft.SeatCount} vé) và vừa hỏi về phim {lastAsked}. " +
                        $"Bạn muốn sửa đơn {draft.MovieTitle} hay chuyển sang đặt mới phim {lastAsked}? (Trả lời \"{draft.MovieTitle}\" hoặc \"{lastAsked}\")",
                        "Bé Bắp Memory",
                        []);
                }
            }

            // AI-05: Strictly validate clock time BEFORE modifying draft (reject 25h, 19h80 cleanly!)
            string? targetTime = draft.ShowTimeText;
            bool timeExplicitlyChanged = false;
            if (timeModMatch.Success)
            {
                bool validH = int.TryParse(timeModMatch.Groups[1].Value, out int newH);
                int newM = 0;
                bool validM = !timeModMatch.Groups[2].Success || int.TryParse(timeModMatch.Groups[2].Value, out newM);
                if (!validH || !validM || newH < 0 || newH > 23 || newM < 0 || newM > 59)
                {
                    return new($"Giờ chiếu \"{timeModMatch.Value.Trim()}\" không hợp lệ. Vui lòng nhập khung giờ từ 00:00 đến 23:59.", "POS Validation", []);
                }
                targetTime = $"{newH:00}:{newM:00}";
                timeExplicitlyChanged = true;
            }

            string targetMovie = draft.MovieTitle;
            DateOnly? targetDate = draft.ShowDate;
            // H41 & H42 + BUG-04 + BUG-07: Parse explicit/relative date from modification message ("đổi sang ngày kia", "đổi sang ngày hôm qua", "đổi sang phim Coco ngày kia")!
            if (hasDateMentionInMsg)
            {
                DateTime nowUtcMod = DateTime.UtcNow;
                DateOnly todayLocalMod = DateOnly.FromDateTime(new DateTimeOffset(nowUtcMod, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DateTime);
                string? dateErr = ValidateQuickOrderPrompt(message, todayLocalMod, nowUtcMod, out var modDate, out _, out _);
                if (!string.IsNullOrWhiteSpace(dateErr))
                    return new(dateErr, "POS Validation", []);
                if (modDate is DateOnly parsedModDate)
                {
                    targetDate = parsedModDate;
                    if (!timeExplicitlyChanged)
                        targetTime = null;
                }
            }
            string? explicitFormatInMsg = norm.Contains("3d") ? "3D" : norm.Contains("2d") ? "2D" : null;
            // AI-04: ALWAYS preserve draft.FormatCode unless user explicitly overrides it (or switches movie)
            string? targetFormat = explicitFormatInMsg ?? draft.FormatCode;
            int targetSeatCount = draft.SeatCount;
            string targetSeatType = draft.SeatType;
            var excluded = new HashSet<string>(draft.ExcludedSeats, StringComparer.OrdinalIgnoreCase);

            // AI-10 + BUG-04 + BUG-05 + BUG-14 + BUG-15: Switch movie cleanly (with or without word "phim"), preserving date & count!
            if (isMovieSwitchMod)
            {
                if (!string.IsNullOrWhiteSpace(implicitSwitchMovieTitle))
                {
                    targetMovie = implicitSwitchMovieTitle;
                }
                else if (ExplicitMovieRegex().Match(message) is { Success: true } swMatch)
                {
                    string rawNewMovie = swMatch.Groups[1].Value.Trim();
                    targetMovie = Regex.Replace(rawNewMovie,
                        @"\s+(?:ng[àa]y\s+kia|ng[àa]y\s+mai|h[ôo]m\s+nay|h[ôo]m\s+qua|ng[àa]y\s+\d.*|\d+\s*(?:v[ée]|gh[ếe]).*|2d|3d|l[úu]c\s+\d.*).*$",
                        string.Empty, RegexOptions.IgnoreCase).Trim();
                }

                if (!timeExplicitlyChanged) targetTime = null;
                targetFormat = explicitFormatInMsg;
                if (!hasDateMentionInMsg) targetDate = null;
                excluded.Clear();

                // BUG-16: Reject decimal seat count (e.g. "đổi sang phim Coco 1,5 vé") instead of silently keeping old count!
                if (Regex.Match(message, @"(?<!\d)(\d+[.,]\d+)\s*(?:vé|ve|ghế|ghe|người|nguoi|khách|khach)\b", RegexOptions.IgnoreCase) is { Success: true } decSw)
                    return new($"Số lượng vé \"{decSw.Groups[1].Value}\" phải là số nguyên (từ 1 đến 8 ghế).", "POS Validation", []);
                if (ExtractFinalRequestedSeatCount(message, out _) is int sc)
                    targetSeatCount = sc;
            }

            // AI-11: Format-only change ("đổi sang 3D") -> let QuickOrderAsync find the matching 3D showtime on the same date
            if (isFormatChangeMod && !timeExplicitlyChanged)
            {
                targetTime = null;
            }

            if (Regex.Match(message, @"(?<!\d)(\d+[.,]\d+)\s*(?:vé|ve|ghế|ghe|người|nguoi|khách|khach)\b", RegexOptions.IgnoreCase) is { Success: true } decMod)
                return new($"Số lượng vé \"{decMod.Groups[1].Value}\" phải là số nguyên (từ 1 đến 8 ghế).", "POS Validation", []);

            int subDelta = 0;
            if (isRelativeAddMod)
            {
                int delta = ExtractFinalRequestedSeatCount(message, out _) ?? 1;
                targetSeatCount = draft.SeatCount + delta;
            }
            else if (isRelativeSubMod)
            {
                subDelta = ExtractFinalRequestedSeatCount(message, out _) ?? 1;
                targetSeatCount = draft.SeatCount - subDelta;
                if (targetSeatCount <= 0)
                    return new("Số lượng vé phải ít nhất là 1. Nếu bạn muốn hủy đơn nháp, hãy nhắn \"Thôi không đặt nữa\".", "POS Validation", []);
            }
            else if (isSetCountMod)
            {
                if (ExtractFinalRequestedSeatCount(message, out _) is int nc)
                    targetSeatCount = nc;
                if (norm.Contains("vip")) targetSeatType = "VIP";
                else if (norm.Contains("sweetbox") || norm.Contains("ghe doi")) targetSeatType = "Sweetbox";
                else if (norm.Contains("thuong")) targetSeatType = "Standard";
            }

            // AI-07 & AI-09 & BUG-13 & BUG-17: Apply seat exclusions & explicit seat requests safely!
            foreach (var c in msgExCodes) excluded.Add(c);
            List<string> targetRequestedSeats;
            if (isRelativeSubMod && msgReqCodes.Count > 0)
            {
                var draftSeatNormSet = draft.SelectedSeats.Select(NormalizeSeatCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var notInDraft = msgReqCodes.Where(c => !draftSeatNormSet.Contains(NormalizeSeatCode(c))).ToList();
                if (notInDraft.Count > 0)
                {
                    return new(
                        $"Ghế {string.Join(", ", notInDraft)} không nằm trong đơn nháp hiện tại ({string.Join(", ", draft.SelectedSeats)}). Đơn nháp vẫn được giữ nguyên.",
                        "POS Validation",
                        []);
                }
                if (msgReqCodes.Count != subDelta)
                {
                    return new(
                        $"Bạn yêu cầu hủy {subDelta} vé nhưng đã nêu {msgReqCodes.Count} ghế ({string.Join(", ", msgReqCodes)}). Bạn muốn bỏ ghế nào trong {string.Join(", ", draft.SelectedSeats)}?",
                        "Bé Bắp Memory",
                        []);
                }

                foreach (var c in msgReqCodes) excluded.Add(c);
                var keptFromDraft = draft.SelectedSeats
                    .Where(s => !excluded.Contains(NormalizeSeatCode(s)))
                    .ToList();
                targetRequestedSeats = keptFromDraft;
            }
            else
            {
                targetRequestedSeats = [.. msgReqCodes];
            }

            // AI-06: Preserve pinned seats when extending count (e.g. A1 A2 + "thêm 1 vé nữa" -> A1 A2 A3!)
            if (targetRequestedSeats.Count == 0 &&
                !isMovieSwitchMod && !timeExplicitlyChanged && !isFormatChangeMod &&
                draft.HasPinnedSeats && draft.SelectedSeats.Length > 0 &&
                targetSeatCount != draft.SeatCount && targetSeatCount is >= 1 and <= 8)
            {
                var extended = await TryExtendPinnedSeatsAsync(draft.ShowtimeId, draft.SelectedSeats, targetSeatCount, excluded, ct);
                if (extended is { Count: > 0 })
                    targetRequestedSeats = extended;
            }

            string seatTypePart = targetSeatType switch
            {
                "VIP" => " ghế VIP",
                "Sweetbox" => " ghế đôi",
                _ => string.Empty
            };
            string datePart = targetDate is DateOnly d ? $" ngày {d:dd/MM/yyyy}" : string.Empty;
            string timePart = !string.IsNullOrWhiteSpace(targetTime) ? $" {targetTime}" : string.Empty;
            string formatPart = !string.IsNullOrWhiteSpace(targetFormat) ? $" {targetFormat}" : string.Empty;
            string reqSeatsPart = targetRequestedSeats.Count > 0 ? $" ghế {string.Join(" ", targetRequestedSeats)}" : string.Empty;
            string excludePart = excluded.Count > 0 ? $" không lấy ghế {string.Join(" ", excluded)}" : string.Empty;

            effectiveBookingPrompt = $"{targetSeatCount} vé{seatTypePart} phim {targetMovie}{datePart}{timePart}{formatPart}{reqSeatsPart}{excludePart}";
        }

        bool isBookingCommand = !isInfoQuestion && (
            resolvedFromPending ||
            isDraftModification ||
            ((norm.Contains("dat ") || norm.Contains("chon ") || norm.Contains("mua ") || norm.Contains("lay ") ||
              SeatCountRegex().IsMatch(message) || WordSeatCountRegex().IsMatch(message)) &&
             (norm.Contains("ve") || norm.Contains("ghe") || norm.Contains("sweetbox") || norm.Contains("vip")) &&
             !norm.Contains("hoan ve") && !norm.Contains("huy ve") && !norm.Contains("doi diem")));

        if (isBookingCommand)
        {
            var quick = await QuickOrderAsync(employeeId, new PosAiQuickOrderRequest(effectiveBookingPrompt), ct);
            if (!quick.Success)
            {
                // AI-01: Save pending clarification if QuickOrder asked a seat-count or seat-type disambiguation question!
                if (quick.Message.Contains("Bạn yêu cầu", StringComparison.OrdinalIgnoreCase) ||
                    quick.Message.Contains("Mâu thuẫn loại ghế", StringComparison.OrdinalIgnoreCase))
                {
                    PendingClarifications[employeeId] = new PosAiPendingClarification(effectiveBookingPrompt, DateTime.UtcNow);
                }
                return new(quick.Message, quick.PoweredBy, []);
            }

            PendingClarifications.TryRemove(employeeId, out _);

            // Save/update stateful booking draft in memory for multi-turn follow-ups!
            if (quick.ShowtimeId is int sid && quick.StartsAt is DateTimeOffset st && !string.IsNullOrWhiteSpace(quick.MovieTitle))
            {
                ExtractSeatConstraints(effectiveBookingPrompt, out var resolvedReqCodes, out _, out var exCodes, out _);
                string resolvedSeatType = norm.Contains("vip") ? "VIP"
                    : (norm.Contains("sweetbox") || norm.Contains("ghe doi")) ? "Sweetbox"
                    : "Any";
                string[] pickedCodes = quick.SelectedSeatCodes?.ToArray() ?? [];
                ActiveDrafts[employeeId] = new PosAiBookingDraft(
                    MovieTitle: quick.MovieTitle,
                    ShowtimeId: sid,
                    ShowDate: DateOnly.FromDateTime(st.DateTime),
                    ShowTimeText: st.ToString("HH:mm", CultureInfo.InvariantCulture),
                    FormatCode: quick.FormatCode ?? "2D",
                    SeatCount: pickedCodes.Length,
                    SeatType: resolvedSeatType,
                    SelectedSeats: pickedCodes,
                    ExcludedSeats: exCodes.ToArray(),
                    HasPinnedSeats: resolvedReqCodes.Count > 0,
                    EstimatedTicketTotal: quick.EstimatedTicketTotal,
                    EstimatedProductTotal: quick.EstimatedProductTotal,
                    UpdatedAtUtc: DateTime.UtcNow);
                LastAskedMovies.TryRemove(employeeId, out _);
            }

            // WYSIWYG: serialize exact resolved QuickOrderResult JSON so clicking Apply NEVER re-parses or changes dates!
            string serializedQuick = JsonSerializer.Serialize(quick);
            return new(
                $"{quick.Message}\nTạm tính vé: {quick.EstimatedTicketTotal.ToString("N0", ViCulture)}đ" +
                (quick.EstimatedProductTotal > 0 ? $" · Bắp nước: {quick.EstimatedProductTotal.ToString("N0", ViCulture)}đ" : "") +
                "\nBấm nút bên dưới để mở thẳng sơ đồ ghế đã tick sẵn!",
                quick.PoweredBy,
                [new("Áp dụng & Mở sơ đồ ghế", "ApplyQuickOrder", serializedQuick)]);
        }

        return null;
    }

    private async Task<List<string>?> TryExtendPinnedSeatsAsync(
        int showtimeId,
        string[] currentSeatCodes,
        int targetCount,
        HashSet<string> excludedCodes,
        CancellationToken ct)
    {
        var seatMap = await showtimeService.GetSeatMapAsync(showtimeId, ct);
        if (seatMap is null) return null;

        var byNormCode = seatMap.Seats.ToDictionary(s => NormalizeSeatCode(s.Code), StringComparer.OrdinalIgnoreCase);
        var currentSeats = currentSeatCodes
            .Select(c => byNormCode.GetValueOrDefault(NormalizeSeatCode(c)))
            .Where(s => s is not null)
            .Cast<PosShowtimeSeat>()
            .OrderBy(s => s.Column)
            .ToList();

        if (currentSeats.Count == 0 || currentSeats.Select(s => s.Row).Distinct().Count() != 1)
            return null;

        if (targetCount < currentSeats.Count)
        {
            var shrunk = currentSeats.Take(targetCount).ToList();
            if (PosSeatSelectionRules.FindGaps(seatMap.Seats, shrunk.Select(s => s.SeatId).ToHashSet()).Count == 0)
                return shrunk.Select(s => s.Code).ToList();
            return null;
        }

        int row = currentSeats[0].Row;
        string seatType = currentSeats[0].SeatType;
        var rowSeats = seatMap.Seats
            .Where(s => s.Row == row && s.SeatType == seatType && s.Availability == PosSeatAvailability.Available && s.Price.HasValue && !excludedCodes.Contains(NormalizeSeatCode(s.Code)))
            .OrderBy(s => s.Column)
            .ToList();

        int needed = targetCount - currentSeats.Count;
        int minCol = currentSeats[0].Column;
        int maxCol = currentSeats[^1].Column;

        // Try extending to the right first (e.g. A1, A2 -> A1, A2, A3), then to the left
        var candidates = new List<List<PosShowtimeSeat>>();
        var rightExt = rowSeats.Where(s => s.Column >= minCol && s.Column <= maxCol + needed).ToList();
        if (rightExt.Count == targetCount && rightExt[^1].Column - rightExt[0].Column == targetCount - 1)
            candidates.Add(rightExt);

        var leftExt = rowSeats.Where(s => s.Column >= minCol - needed && s.Column <= maxCol).ToList();
        if (leftExt.Count == targetCount && leftExt[^1].Column - leftExt[0].Column == targetCount - 1)
            candidates.Add(leftExt);

        foreach (var cand in candidates)
        {
            if (PosSeatSelectionRules.FindGaps(seatMap.Seats, cand.Select(s => s.SeatId).ToHashSet()).Count == 0)
                return cand.Select(s => s.Code).ToList();
        }
        return null;
    }

    // =========================================================================
    // FEEDBACK LOOP (👍 / 👎) — GHI NHẬN ĐÁNH GIÁ NHÂN VIÊN VÀO AUDIT LOG
    // =========================================================================
    public async Task RecordFeedbackAsync(
        int employeeId,
        PosAiFeedbackRequest request,
        CancellationToken ct = default)
    {
        string prompt = (request.UserPrompt ?? string.Empty).Trim();
        string reply = (request.AssistantReply ?? string.Empty).Trim();
        if (prompt.Length > 200) prompt = prompt[..200];
        if (reply.Length > 250) reply = reply[..250];

        logger.LogInformation("AI_POS_FEEDBACK: EmployeeId={EmployeeId}, Helpful={Helpful}, PoweredBy={PoweredBy}, Screen={Screen}",
            employeeId, request.IsHelpful, request.PoweredBy, request.ScreenName ?? "-");

        try
        {
            db.AuditLogs.Add(new Cinema.DAL.Entities.AuditLog
            {
                ActorUserId = employeeId,
                EntityType = "PosAi",
                EntityKey = request.ScreenName ?? "Chat",
                ActionCode = request.IsHelpful ? "AiFeedbackPositive" : "AiFeedbackNegative",
                OccurredAtUtc = DateTime.UtcNow,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    helpful = request.IsHelpful,
                    poweredBy = request.PoweredBy,
                    screen = request.ScreenName,
                    prompt,
                    reply
                })
            });
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning("AI_POS_FEEDBACK_LOG_ERROR: {Message}", ex.Message);
        }
    }

    // =========================================================================
    // AI ĐIỀN NHANH HỒ SƠ ĐĂNG KÝ HỘI VIÊN (MEMBER REGISTRATION QUICK-FILL)
    // =========================================================================
    public async Task<PosAiParseMemberResult> ParseMemberAsync(
        PosAiParseMemberRequest request,
        CancellationToken ct = default)
    {
        string raw = (request.RawText ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(raw))
            return new(false, null, null, null, null, null, "POS Copilot", "Nhập 1 dòng thông tin khách (Họ tên, SĐT, Email, Ngày sinh...) rồi bấm Điền nhanh.");

        if (raw.Length > 300)
            raw = raw[..300];

        // 0. Pre-detect obviously invalid tokens (bad date like 31/02/2025, malformed email like abc@gmail, bad phone like 12345)
        var validationErrors = DetectInvalidMemberTokens(raw);
        if (validationErrors.Count > 0)
        {
            return new(false, null, null, null, null, null, "POS Validation",
                "Dữ liệu chưa hợp lệ: " + string.Join("; ", validationErrors) + ". Vui lòng kiểm tra lại trước khi điền.");
        }

        // 1. Try LLM extraction with strict Vietnamese name protection
        string systemPrompt =
            "Bạn là bộ tách thông tin đăng ký hội viên rạp chiếu phim Việt Nam. " +
            "Đọc câu đầu vào và trả về DUY NHẤT 1 JSON object hợp lệ (KHÔNG markdown):\n" +
            "{ \"fullName\": \"Nguyễn Văn A\", \"phone\": \"0909123456\", \"email\": \"a@gmail.com\", \"birthDate\": \"2002-05-15\", \"gender\": \"Male\" | \"Female\" | \"Other\" | null }\n" +
            "Quy tắc BẮT BUỘC:\n" +
            "- CHÚ Ý QUAN TRỌNG: Chữ 'Nam' trong họ tên (VD: 'Nguyễn Văn Nam', 'Lê Hoàng Nam') là TÊN NGƯỜI, TUYỆT ĐỐI KHÔNG cắt chữ 'Nam' ra khỏi fullName! Chỉ gán gender='Male' nếu có từ 'giới tính nam' hoặc chữ 'nam' đứng riêng biệt ngoài họ tên.\n" +
            "- fullName chỉ chứa họ tên thật, bỏ các từ đệm như 'Chị tên', 'Anh tên', 'Em tên', 'Tôi tên', 'số điện thoại', 'sinh ngày', 'email', 'giới tính'. KHÔNG đưa số, email, hay ngày sinh vào fullName.\n" +
            "- Hỗ trợ mọi định dạng ngày sinh: '15/08/2000', '2001-12-25', 'ngày 20 tháng 10 năm 1999' -> chuyển chuẩn về yyyy-MM-dd.\n" +
            "- phone chỉ giữ đúng 10 chữ số bắt đầu bằng 0; nếu không có hoặc sai để null.\n" +
            "- Viết hoa chữ cái đầu họ tên tiếng Việt.";

        var (aiRaw, poweredBy) = await TryCallLlmTextAsync(systemPrompt, raw, [], ct, maxTokens: 320, temperature: 0.05);
        if (!string.IsNullOrWhiteSpace(aiRaw) && TryParseMemberJson(aiRaw, out var aiParsed) && aiParsed is not null)
        {
            // Guardrail: validate extracted fields so LLM cannot leak garbage into FullName
            string? cleanName = SanitizeExtractedName(aiParsed.FullName);
            string? cleanEmail = !string.IsNullOrWhiteSpace(aiParsed.Email) && CustomerProfileRules.IsEmailValid(aiParsed.Email)
                ? aiParsed.Email : null;
            string? cleanPhone = !string.IsNullOrWhiteSpace(aiParsed.Phone) && CustomerPhoneRules.IsValid(aiParsed.Phone)
                ? aiParsed.Phone : null;
            DateOnly? cleanDob = aiParsed.BirthDate is DateOnly d &&
                d >= CustomerProfileRules.EarliestBirthDate && d <= CustomerProfileRules.LatestBirthDate
                ? d : null;

            bool hasAny = cleanName is not null || cleanPhone is not null || cleanEmail is not null || cleanDob is not null;
            if (hasAny)
            {
                return new(true, cleanName, cleanPhone, cleanEmail, cleanDob, aiParsed.Gender, poweredBy,
                    "Đã tách và điền sẵn thông tin khách.");
            }
        }

        // 2. Deterministic offline fallback parser (handles ISO dates, Vietnamese prose dates, and protects "Nam" in names!)
        return ParseMemberDeterministically(raw);
    }

    private static List<string> DetectInvalidMemberTokens(string raw)
    {
        var errors = new List<string>();

        // Check malformed email (contains '@' but fails valid email rule)
        foreach (Match m in Regex.Matches(raw, @"\S+@\S+"))
        {
            string candidate = m.Value.TrimEnd('.', ',', ';', ')', ']');
            if (!CustomerProfileRules.IsEmailValid(candidate))
                errors.Add($"Email \"{candidate}\" không hợp lệ");
        }

        // Check dd/MM/yyyy dates for impossible calendar dates like 31/02/2025
        foreach (Match m in BirthDateRegex().Matches(raw))
        {
            if (int.TryParse(m.Groups[1].Value, out int d) &&
                int.TryParse(m.Groups[2].Value, out int mo) &&
                int.TryParse(m.Groups[3].Value, out int y))
            {
                if (!DateOnly.TryParse($"{y:0000}-{mo:00}-{d:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ||
                    parsed < CustomerProfileRules.EarliestBirthDate || parsed > CustomerProfileRules.LatestBirthDate)
                {
                    errors.Add($"Ngày sinh \"{m.Value}\" không hợp lệ");
                }
            }
        }

        // Check yyyy-MM-dd dates
        foreach (Match m in IsoBirthDateRegex().Matches(raw))
        {
            if (int.TryParse(m.Groups[1].Value, out int y) &&
                int.TryParse(m.Groups[2].Value, out int mo) &&
                int.TryParse(m.Groups[3].Value, out int d))
            {
                if (!DateOnly.TryParse($"{y:0000}-{mo:00}-{d:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ||
                    parsed < CustomerProfileRules.EarliestBirthDate || parsed > CustomerProfileRules.LatestBirthDate)
                {
                    errors.Add($"Ngày sinh \"{m.Value}\" không hợp lệ");
                }
            }
        }

        // Check multiple distinct phones in one input
        var allPhones = PhoneRegex().Matches(raw)
            .Select(m => NormalizePhone(m.Value))
            .Distinct()
            .ToList();
        if (allPhones.Count > 1)
            errors.Add("Phát hiện nhiều hơn 1 số điện thoại trong cùng yêu cầu (vui lòng chỉ nhập 1 SĐT)");

        // Check standalone numeric tokens that look like invalid phone numbers (5-12 digits not part of a valid date/phone)
        string withoutDatesAndEmails = EmailRegex().Replace(raw, " ");
        withoutDatesAndEmails = PhoneRegex().Replace(withoutDatesAndEmails, " ");
        withoutDatesAndEmails = BirthDateRegex().Replace(withoutDatesAndEmails, " ");
        withoutDatesAndEmails = IsoBirthDateRegex().Replace(withoutDatesAndEmails, " ");
        withoutDatesAndEmails = ViProseBirthDateRegex().Replace(withoutDatesAndEmails, " ");
        foreach (Match m in Regex.Matches(withoutDatesAndEmails, @"\b\d{5,12}\b"))
        {
            if (!CustomerPhoneRules.IsValid(m.Value))
                errors.Add($"SĐT \"{m.Value}\" phải gồm đúng 10 chữ số bắt đầu bằng 0");
        }

        return errors;
    }

    private static PosAiParseMemberResult ParseMemberDeterministically(string raw)
    {
        string working = raw;

        string? phone = null;
        var pm = PhoneRegex().Match(working);
        if (pm.Success)
        {
            phone = NormalizePhone(pm.Value);
            working = working.Replace(pm.Value, " , ");
        }

        string? email = null;
        var em = EmailRegex().Match(working);
        if (em.Success)
        {
            email = em.Value;
            working = working.Replace(em.Value, " , ");
        }

        DateOnly? birthDate = null;
        var vm = ViProseBirthDateRegex().Match(working);
        if (vm.Success &&
            int.TryParse(vm.Groups[1].Value, out int vd) &&
            int.TryParse(vm.Groups[2].Value, out int vmo) &&
            int.TryParse(vm.Groups[3].Value, out int vy) &&
            DateOnly.TryParse($"{vy:0000}-{vmo:00}-{vd:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var vDate))
        {
            birthDate = vDate;
            working = working.Replace(vm.Value, " , ");
        }

        if (birthDate is null)
        {
            var im = IsoBirthDateRegex().Match(working);
            if (im.Success &&
                int.TryParse(im.Groups[1].Value, out int iy) &&
                int.TryParse(im.Groups[2].Value, out int imo) &&
                int.TryParse(im.Groups[3].Value, out int id) &&
                DateOnly.TryParse($"{iy:0000}-{imo:00}-{id:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var iDate))
            {
                birthDate = iDate;
                working = working.Replace(im.Value, " , ");
            }
        }

        if (birthDate is null)
        {
            var dm = BirthDateRegex().Match(working);
            if (dm.Success &&
                int.TryParse(dm.Groups[1].Value, out int d) &&
                int.TryParse(dm.Groups[2].Value, out int m) &&
                int.TryParse(dm.Groups[3].Value, out int y) &&
                DateOnly.TryParse($"{y:0000}-{m:00}-{d:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dDate))
            {
                birthDate = dDate;
                working = working.Replace(dm.Value, " , ");
            }
        }

        // Gender: match explicit "giới tính nam/nữ/khác" OR standalone token separated by comma/delimiter (NOT inside a full name!)
        string? gender = null;
        var explicitGender = Regex.Match(working, @"(?:giới\s+tính|gioi\s+tinh)\s*:?\s*(nam|nữ|nu|khác|khac|male|female|other)\b", RegexOptions.IgnoreCase);
        if (explicitGender.Success)
        {
            gender = MapGenderToken(explicitGender.Groups[1].Value);
            working = working.Remove(explicitGender.Index, explicitGender.Length);
        }
        else
        {
            // Match standalone gender segment between commas/delimiters (e.g. ", Nam" or "^nam ,")
            var segments = working.Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                if (MapGenderToken(segments[i]) is { } g)
                {
                    gender = g;
                    segments.RemoveAt(i);
                    break;
                }
            }
            working = string.Join(" ", segments);
        }

        // Strip conversational Vietnamese prefixes & labels
        working = Regex.Replace(working, @"\b(chị\s+tên|anh\s+tên|em\s+tên|tôi\s+tên|khách\s+tên|số\s+điện\s+thoại|điện\s+thoại|sdt|sđt|email|mail|ngày\s+sinh|sinh\s+ngày|ns|họ\s+và\s+tên|họ\s+tên|tên\s+là|giới\s+tính)\s*:?", " ", RegexOptions.IgnoreCase);
        working = Regex.Replace(working, @"[,;|/\.\-]+", " ");
        working = Regex.Replace(working, @"\s+", " ").Trim();

        string? fullName = SanitizeExtractedName(working);
        bool any = fullName is not null || phone is not null || email is not null || birthDate is not null;
        return new(any, fullName, phone, email, birthDate, gender, "POS Smart Parser",
            any ? "Đã tách và điền sẵn thông tin khách." : "Không nhận diện được thông tin hợp lệ từ đoạn nhập.");
    }

    private static string? MapGenderToken(string token) => token.Trim().ToLowerInvariant() switch
    {
        "nam" or "male" => "Male",
        "nữ" or "nu" or "female" => "Female",
        "khác" or "khac" or "other" => "Other",
        _ => null
    };

    private static string? SanitizeExtractedName(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return null;
        string cleaned = Regex.Replace(rawName.Trim(), @"\s+", " ");
        if (cleaned.Any(char.IsDigit) || cleaned.Contains('@'))
            return null;
        if (!CustomerProfileRules.IsNameValid(cleaned))
            return null;
        return ViCulture.TextInfo.ToTitleCase(cleaned.ToLower(ViCulture));
    }

    private static bool TryParseMemberJson(string raw, out PosAiParseMemberResult? result)
    {
        result = null;
        try
        {
            int first = raw.IndexOf('{');
            int last = raw.LastIndexOf('}');
            if (first < 0 || last <= first) return false;
            using var doc = JsonDocument.Parse(raw[first..(last + 1)]);
            var r = doc.RootElement;

            string? GetStr(string name) => r.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String
                ? p.GetString()?.Trim() : null;

            string? fullName = GetStr("fullName");
            string? phone = GetStr("phone");
            if (phone is not null)
                phone = new string(phone.Where(char.IsAsciiDigit).ToArray());
            if (phone is not { Length: 10 }) phone = null;

            string? email = GetStr("email");
            DateOnly? dob = null;
            if (GetStr("birthDate") is { } dobStr &&
                DateOnly.TryParseExact(dobStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                dob = d;

            string? gender = GetStr("gender");
            if (gender is not ("Male" or "Female" or "Other")) gender = null;

            bool any = !string.IsNullOrWhiteSpace(fullName) || phone is not null || !string.IsNullOrWhiteSpace(email) || dob is not null;
            result = new(any, fullName, phone, email, dob, gender, "AI", any ? "Đã điền sẵn thông tin từ AI." : "Không tách được thông tin.");
            return any;
        }
        catch { return false; }
    }

    // =========================================================================
    // SHARED TEXT LLM HELPER (Groq 120B -> Llama 70B -> Gemini)
    // =========================================================================
    private async Task<(string? Text, string PoweredBy)> TryCallLlmTextAsync(
        string systemPrompt,
        string userMessage,
        List<(string Role, string Text)> history,
        CancellationToken ct,
        int maxTokens = 800,
        double temperature = 0.4)
    {
        string? groqKey = configuration["AiAssistant:ApiKey"];
        if (!string.IsNullOrWhiteSpace(groqKey))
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

                var messages = new List<object> { new { role = "system", content = systemPrompt } };
                foreach (var (role, text) in history)
                    messages.Add(new { role, content = text });
                messages.Add(new { role = "user", content = userMessage });

                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(8);

                foreach (var model in models)
                {
                    object payload = model.Contains("gpt-oss", StringComparison.OrdinalIgnoreCase)
                        ? new { model, reasoning_effort = "low", messages, temperature, max_tokens = Math.Max(maxTokens, 1024) }
                        : new { model, messages, temperature, max_tokens = maxTokens };

                    using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions")
                    {
                        Content = JsonContent.Create(payload)
                    };
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", groqKey);

                    using var res = await client.SendAsync(req, ct);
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
                logger.LogWarning("POS_AI_TEXT_GROQ_FALLBACK: {Message}", ex.Message);
            }
        }

        string? geminiKey = configuration["Gemini:ApiKey"];
        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            var text = await TryCallGeminiJsonAsync(geminiKey, systemPrompt, userMessage, ct);
            if (!string.IsNullOrWhiteSpace(text))
                return (text, "Gemini Flash");
        }

        return (null, "POS Live DB");
    }

    private static bool TryReadTwoJsonFields(string raw, string field1, string field2, out string val1, out string val2)
    {
        val1 = string.Empty;
        val2 = string.Empty;
        try
        {
            int first = raw.IndexOf('{');
            int last = raw.LastIndexOf('}');
            if (first < 0 || last <= first) return false;
            using var doc = JsonDocument.Parse(raw[first..(last + 1)]);
            if (doc.RootElement.TryGetProperty(field1, out var p1) && p1.ValueKind == JsonValueKind.String &&
                doc.RootElement.TryGetProperty(field2, out var p2) && p2.ValueKind == JsonValueKind.String)
            {
                val1 = p1.GetString() ?? string.Empty;
                val2 = p2.GetString() ?? string.Empty;
                return !string.IsNullOrWhiteSpace(val1) && !string.IsNullOrWhiteSpace(val2);
            }
        }
        catch { }
        return false;
    }
}
