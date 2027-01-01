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
    [GeneratedRegex(@"\b0\d{9}\b")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"\b(?:ORD|POS|WEB)-[A-Z0-9-]{4,30}\b", RegexOptions.IgnoreCase)]
    private static partial Regex OrderCodeRegex();

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\b(\d{1,2})[/\-.](\d{1,2})[/\-.](\d{4})\b")]
    private static partial Regex BirthDateRegex();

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
            if (request.HasFreeTicket && request.SeatCount > 0)
            {
                tips.Add($"Hội viên {request.MemberName} ({request.MemberTier}) đang có quyền VÉ 2D MIỄN PHÍ — nhắc khách tick ô \"Dùng quyền vé 2D\" để được giảm ngay!");
            }
            else if (request.MemberPoints >= PosMemberPolicy.PointsPerDiscount)
            {
                long usablePoints = (request.MemberPoints / PosMemberPolicy.PointsPerDiscount) * PosMemberPolicy.PointsPerDiscount;
                decimal maxDiscount = PosMemberPolicy.GetDiscount(usablePoints);
                tips.Add($"Hội viên {request.MemberName} ({request.MemberTier}) có {request.MemberPoints.ToString("N0", ViCulture)} điểm — có thể dùng giảm tới {maxDiscount.ToString("N0", ViCulture)}đ ngay trên đơn này.");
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
            : "Đơn hàng đã đầy đủ vé và bắp nước. Chúc bạn thanh toán nhanh gọn!";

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
            ? $"Nhân viên quầy hoàn tác trạng thái soát vé cho ghế {request.SeatCodes ?? "đã chọn"} do: {shortInput}. Vé đã được mở lại để khách quét vào cổng."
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
            message = message[..400];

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

        // 3. Optional live lookup: Phone -> Member, OrderCode -> Order
        var actions = new List<PosAiActionDto>();
        string memberLookupBlock = string.Empty;
        var phoneMatch = PhoneRegex().Match(message);
        if (phoneMatch.Success)
        {
            string phone = phoneMatch.Value;
            var member = await db.Members.AsNoTracking()
                .Where(m => m.Phone == phone)
                .Select(m => new { m.FullName, m.TierCode, m.SpendablePoints, m.IsActive })
                .FirstOrDefaultAsync(ct);

            if (member is not null)
            {
                memberLookupBlock = $"Tra cứu SĐT {phone}: Hội viên {member.FullName}, hạng {member.TierCode}, điểm khả dụng {member.SpendablePoints.ToString("N0", ViCulture)}, trạng thái {(member.IsActive ? "Hoạt động" : "Đang khóa")}.";
                actions.Add(new($"Mở Hội viên {member.FullName}", "OpenMembers", phone));
            }
            else
            {
                memberLookupBlock = $"Tra cứu SĐT {phone}: Chưa có tài khoản hội viên trong hệ thống.";
                actions.Add(new("Mở mục Thành viên", "OpenMembers", phone));
            }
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
                        .Select(g => $"{g.Key}: còn {g.Count()} ghế ({g.First().Price!.Value.ToString("N0", ViCulture)}đ)");
                    string breakdown = string.Join(", ", byType);
                    scSb.Append($" Ghế trống hiện tại của suất đang mở: {(string.IsNullOrEmpty(breakdown) ? "Hết ghế trống" : breakdown)}.");
                }
            }
            if (!string.IsNullOrWhiteSpace(ctx.MemberSummary))
                scSb.Append($" Hồ sơ hội viên đang mở: {ctx.MemberSummary}.");
            screenContextBlock = scSb.ToString();
        }

        // 4. Contextual smart Action Buttons
        string qLower = message.ToLowerInvariant();
        if (actions.Count == 0)
        {
            var matchedShowtime = upcomingShowtimes.FirstOrDefault(s =>
                qLower.Contains(s.Title.ToLowerInvariant()) ||
                (qLower.Contains("sắp chiếu") || qLower.Contains("suất") || qLower.Contains("phim")));
            if (matchedShowtime is not null && (qLower.Contains("suất") || qLower.Contains("phim") || qLower.Contains("ghế") || qLower.Contains("bán vé")))
            {
                var stLocal = new DateTimeOffset(matchedShowtime.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                actions.Add(new($"Mở suất {matchedShowtime.Title} {stLocal:HH:mm}", "OpenShowtime", matchedShowtime.ShowtimeId.ToString(CultureInfo.InvariantCulture)));
            }

            if (qLower.Contains("ca") || qLower.Contains("kết ca") || qLower.Contains("tiền mặt") || qLower.Contains("lệch"))
                actions.Add(new("Mở Quản lý ca", "OpenShifts"));
            if (qLower.Contains("soát") || qLower.Contains("quét") || qLower.Contains("cổng"))
                actions.Add(new("Mở Soát vé", "OpenCheckIn"));
            if (qLower.Contains("hoàn") || qLower.Contains("hủy") || qLower.Contains("hóa đơn"))
                actions.Add(new("Mở Hóa đơn & Hủy vé", "OpenOrders"));
            if (qLower.Contains("hội viên") || qLower.Contains("thành viên") || qLower.Contains("điểm"))
                actions.Add(new("Mở Thành viên", "OpenMembers"));
            if (actions.Count == 0 && (qLower.Contains("bán vé") || qLower.Contains("đặt vé") || qLower.Contains("mua vé") || qLower.Contains("lịch chiếu")))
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
        sb.AppendLine("\n[Quy trình quầy]");
        sb.AppendLine("- Điểm hội viên: Tích 1 điểm / 1.000đ tiền vé (Gold >= 2.000 điểm hạng nhân 1,2x; Diamond >= 5.000 nhân 1,5x). Đổi điểm trừ trực tiếp ở màn Thanh toán (100 điểm = 10.000đ).");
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
            else if (qLower.Contains("ca") || qLower.Contains("kết ca") || qLower.Contains("tiền mặt"))
                reply = shiftBlock;
            else if (upcomingShowtimes.Count > 0)
            {
                var top = upcomingShowtimes.Take(4).Select(s =>
                {
                    var local = new DateTimeOffset(s.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
                    return $"• {s.Title} ({local:HH:mm dd/MM}, {s.AuditoriumName}) — còn {Math.Max(0, s.TotalSeats - s.SoldOrHeld)} ghế";
                });
                reply = "Các suất chiếu sắp mở bán:\n" + string.Join("\n", top);
            }
            else
            {
                reply = "Mình đang sẵn sàng hỗ trợ! Bạn có thể hỏi về suất chiếu sắp tới, ca làm việc hiện tại, quy trình hoàn vé hoặc gửi SĐT / mã hóa đơn để mình tra nhanh nhé.";
            }
        }

        return new PosAiChatResult(reply.Trim(), poweredBy, actions.Take(3).ToArray());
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

        string systemPrompt =
            "Bạn là bộ tách thông tin đăng ký hội viên rạp chiếu phim. " +
            "Đọc câu đầu vào và trả về DUY NHẤT 1 JSON object hợp lệ (KHÔNG markdown):\n" +
            "{ \"fullName\": \"Nguyễn Văn A\", \"phone\": \"0909123456\", \"email\": \"a@gmail.com\", \"birthDate\": \"2002-05-15\", \"gender\": \"Male\" | \"Female\" | \"Other\" | null }\n" +
            "Quy tắc: Để null nếu thông tin không có. phone chỉ giữ 10 chữ số bắt đầu bằng 0. birthDate định dạng yyyy-MM-dd. Viết hoa chữ cái đầu họ tên tiếng Việt.";

        var (aiRaw, poweredBy) = await TryCallLlmTextAsync(systemPrompt, raw, [], ct, maxTokens: 300, temperature: 0.1);
        if (!string.IsNullOrWhiteSpace(aiRaw) && TryParseMemberJson(aiRaw, out var aiParsed) && aiParsed is not null)
        {
            return aiParsed with { PoweredBy = poweredBy };
        }

        // Deterministic offline fallback parser
        string working = raw;
        string? phone = null;
        var pm = PhoneRegex().Match(working);
        if (pm.Success)
        {
            phone = pm.Value;
            working = working.Replace(pm.Value, " ");
        }

        string? email = null;
        var em = EmailRegex().Match(working);
        if (em.Success)
        {
            email = em.Value;
            working = working.Replace(em.Value, " ");
        }

        DateOnly? birthDate = null;
        var dm = BirthDateRegex().Match(working);
        if (dm.Success &&
            int.TryParse(dm.Groups[1].Value, out int d) &&
            int.TryParse(dm.Groups[2].Value, out int m) &&
            int.TryParse(dm.Groups[3].Value, out int y) &&
            y is >= 1920 and <= 2020 &&
            DateOnly.TryParse($"{y:0000}-{m:00}-{d:00}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            birthDate = parsedDate;
            working = working.Replace(dm.Value, " ");
        }

        string? gender = null;
        if (Regex.IsMatch(working, @"\b(nam|male)\b", RegexOptions.IgnoreCase))
        {
            gender = "Male";
            working = Regex.Replace(working, @"\b(nam|male)\b", " ", RegexOptions.IgnoreCase);
        }
        else if (Regex.IsMatch(working, @"\b(nữ|nu|female)\b", RegexOptions.IgnoreCase))
        {
            gender = "Female";
            working = Regex.Replace(working, @"\b(nữ|nu|female)\b", " ", RegexOptions.IgnoreCase);
        }
        else if (Regex.IsMatch(working, @"\b(khác|khac|other)\b", RegexOptions.IgnoreCase))
        {
            gender = "Other";
            working = Regex.Replace(working, @"\b(khác|khac|other)\b", " ", RegexOptions.IgnoreCase);
        }

        working = Regex.Replace(working, @"\b(sdt|sđt|điện thoại|email|mail|ngày sinh|ns|sinh ngày|họ tên|tên|giới tính)\s*:?", " ", RegexOptions.IgnoreCase);
        working = Regex.Replace(working, @"[,;|/\-]+", " ");
        working = Regex.Replace(working, @"\s+", " ").Trim();
        string? fullName = working.Length >= 2 ? ViCulture.TextInfo.ToTitleCase(working.ToLower(ViCulture)) : null;

        bool any = fullName is not null || phone is not null || email is not null || birthDate is not null;
        return new(any, fullName, phone, email, birthDate, gender, "POS Smart Parser",
            any ? "Đã tách và điền sẵn thông tin khách." : "Không nhận diện được thông tin hợp lệ từ đoạn nhập.");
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
