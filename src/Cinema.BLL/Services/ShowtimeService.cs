using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Xếp suất, cấu hình giá theo suất và mở/dừng bán cho Quản lý.</summary>
public sealed class ShowtimeService(ShowtimeRepository showtimes, CinemaDbContext db, ITicketMailQueue ticketMail)
{
    public const int CleanupMinutes = 20;
    private const decimal MaxPrice = 10_000_000m;
    private static readonly string[] Formats = { "2D", "3D" };
    private static readonly string[] SeatTypes = { "Standard", "VIP", "Sweetbox" };

    public async Task<ManagerShowtimeOptions> OptionsAsync(CancellationToken ct)
    {
        DateOnly today = CinemaLocalTime.DateOf(DateTime.UtcNow);
        var movies = await showtimes.SchedulableMoviesAsync(today, ct);
        var rooms = await showtimes.ActiveRoomsAsync(ct);
        var hours = await HoursAsync(ct);
        return new ManagerShowtimeOptions(
            movies.Select(movie => new ManagerMovieOption(movie.MovieId, movie.Title, movie.DurationMinutes,
                movie.StatusOn(today), movie.ReleaseDate)).ToList(),
            rooms.Select(room => new ManagerRoomOption(room.AuditoriumId, room.AuditoriumName, room.Supports3D)).ToList(),
            CleanupMinutes, hours.Opens, hours.Closes);
    }

    public async Task<List<ManagerShowtimeRow>> ListAsync(DateOnly date, CancellationToken ct)
    {
        if (date == DateOnly.MinValue || date == DateOnly.MaxValue)
            throw BusinessRuleException.Invalid("invalid_date", "Ngày chiếu không hợp lệ.");
        var facts = await showtimes.ListAsync(ReportService.ToUtc(date), ReportService.ToUtc(date.AddDays(1)), ct);
        return await RowsAsync(facts, ct);
    }

    public async Task<ManagerShowtimeRow> CreateAsync(int actor, ManagerShowtimeInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_showtime", "Thiếu thông tin suất chiếu.");
        if (!Formats.Contains(input.Format))
            throw BusinessRuleException.Invalid("invalid_format", "Định dạng suất chỉ gồm 2D hoặc 3D.");

        var movie = await showtimes.MovieAsync(input.MovieId, ct)
            ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
        var room = await showtimes.RoomAsync(input.AuditoriumId, ct)
            ?? throw BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");

        if (input.StartsAtLocal.Year < 2000 || input.StartsAtLocal.Year > 2100)
            throw BusinessRuleException.Invalid("invalid_start_time", "Ngày và giờ bắt đầu không hợp lệ.");

        DateTime now = DateTime.UtcNow;
        DateTime startsAt = new DateTimeOffset(DateTime.SpecifyKind(input.StartsAtLocal, DateTimeKind.Unspecified),
            CinemaLocalTime.Offset).UtcDateTime;
        startsAt = startsAt.AddTicks(-(startsAt.Ticks % TimeSpan.TicksPerMinute));
        DateTime endsAt = startsAt.AddMinutes(movie.DurationMinutes);
        DateTime busyUntil = endsAt.AddMinutes(CleanupMinutes);
        var localDate = DateOnly.FromDateTime(input.StartsAtLocal);

        if (startsAt <= now)
            throw BusinessRuleException.Invalid("start_in_past", "Giờ bắt đầu phải ở tương lai.");
        var hours = await HoursAsync(ct);
        var startTime = TimeOnly.FromDateTime(input.StartsAtLocal);
        if (!hours.CanStartAt(startTime))
            throw new BusinessRuleException("outside_hours", hours.Problem(startTime));
        EnsureShowable(movie, localDate);
        EnsureRoomUsable(room, input.Format);

        await EnsureNoOverlapAsync(room.AuditoriumId, startsAt, busyUntil, null, ct);


        var showtime = new Showtime
        {
            MovieId = movie.MovieId,
            AuditoriumId = room.AuditoriumId,
            FormatCode = input.Format,
            StartsAtUtc = startsAt,
            EndsAtUtc = endsAt,
            RoomBusyUntilUtc = busyUntil,
            SalesStatus = ManagerShowtimeStatus.Scheduled,
            CreatedByUserId = actor
        };

        try
        {
            await using var transaction = await showtimes.BeginTransactionAsync(ct);
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.MovieLicense:{movie.MovieId}", ct);
            // Kiểm tra lại sau khi khóa: Admin hoặc Quản lý có thể vừa đổi phim.
            EnsureShowable(await showtimes.MovieAsync(movie.MovieId, ct)
                ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim."), localDate);
            await AuditoriumService.LockLayoutAsync(db, room.AuditoriumId, ct);
            // Admin có thể vừa chuyển phòng sang bảo trì.
            EnsureRoomUsable(await showtimes.RoomAsync(room.AuditoriumId, ct)
                ?? throw BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu."), input.Format);
            var seats = await showtimes.LayoutSeatsAsync(room.AuditoriumId, ct);
            if (!seats.Any(seat => seat.IsActive))
                throw new BusinessRuleException("room_no_seats", "Phòng chưa có ghế đang hoạt động.");
            showtimes.Add(showtime);
            await showtimes.SaveAsync(ct);
            showtimes.AddSeats(seats.Select(seat => new ShowtimeSeat
            {
                ShowtimeId = showtime.ShowtimeId,
                SeatId = seat.SeatId,
                AuditoriumId = room.AuditoriumId,
                SeatType = seat.SeatType,
                IsOpenForSale = seat.IsActive
            }));
            await LogAsync(actor, showtime.ShowtimeId, "ShowtimeCreated", [], now, ct);
            await showtimes.SaveAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (IsOverlap(ex))
        {
            throw new BusinessRuleException("showtime_overlap",
                "Phòng vừa được xếp một suất khác trùng giờ. Hãy tải lại lịch và chọn giờ khác.");
        }

        return await RowAsync(showtime.ShowtimeId, ct);
    }

    public async Task<ManagerShowtimeRow> UpdatePricingAsync(int id, int actor, ManagerPricingInput input, CancellationToken ct)
    {
        if (input is null || new[] { input.Standard, input.Vip, input.Sweetbox, input.Surcharge }
                .Any(amount => amount < 0 || amount > MaxPrice || amount != decimal.Truncate(amount)))
            throw BusinessRuleException.Invalid("invalid_price", "Giá vé và phụ thu phải là số nguyên từ 0 đến 10.000.000 đ.");

        var showtime = await showtimes.TrackedAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("showtime_not_found", "Không tìm thấy suất chiếu.");
        if (showtime.SalesStatus == ManagerShowtimeStatus.Cancelled)
            throw new BusinessRuleException("showtime_cancelled", "Suất đã hủy, không thể đổi giá.");
        if (showtime.StartsAtUtc <= DateTime.UtcNow)
            throw new BusinessRuleException("showtime_started", "Suất đã bắt đầu, không thể đổi giá.");

        // null là giữ tên cũ; chuỗi trống là người dùng đã xóa tên.
        if (input.Surcharge > 0 && input.SurchargeName is not null && string.IsNullOrWhiteSpace(input.SurchargeName))
            throw BusinessRuleException.Invalid("invalid_surcharge_name", "Nhập tên phụ thu khi có tiền phụ thu.");
        string? requestedName = string.IsNullOrWhiteSpace(input.SurchargeName) ? null : input.SurchargeName.Trim();
        if (requestedName is { Length: > ManagerPricingInput.MaxSurchargeNameLength })
            throw BusinessRuleException.Invalid("invalid_surcharge_name",
                $"Tên phụ thu tối đa {ManagerPricingInput.MaxSurchargeNameLength} ký tự.");

        var rules = new List<TicketPriceRule>
        {
            BaseRule(id, "Standard", "Giá suất - Ghế thường", input.Standard),
            BaseRule(id, "VIP", "Giá suất - Ghế VIP", input.Vip),
            BaseRule(id, "Sweetbox", "Giá suất - Ghế đôi", input.Sweetbox)
        };
        await using (var transaction = await showtimes.BeginTransactionAsync(ct))
        {
            var current = await showtimes.ShowtimeRulesAsync([id], ct);
            var surcharges = Surcharges(current).ToArray();
            var primarySurcharge = surcharges.FirstOrDefault();
            bool keepSurcharges = input.Surcharge == surcharges.Sum(rule => rule.Amount);
            if (!keepSurcharges && input.Surcharge > 0)
                rules.Add(new TicketPriceRule
                {
                    ShowtimeId = id, RuleName = requestedName ?? primarySurcharge?.RuleName ?? "Phụ thu suất",
                    RuleType = "Surcharge", DayType = "Any", Amount = input.Surcharge, Priority = 0, IsActive = true
                });

            var before = PriceValues(current,
                await PosTicketPricing.GetAsync(db, id, showtime.FormatCode, showtime.StartsAtUtc, ct));
            if (keepSurcharges && input.Surcharge > 0 && primarySurcharge is not null &&
                requestedName is not null && requestedName != primarySurcharge.RuleName)
            {
                if (await showtimes.RenameSurchargeAsync(primarySurcharge.TicketPriceRuleId, requestedName, ct) == 0)
                    throw new DbUpdateConcurrencyException("The surcharge changed before it could be renamed.");
                primarySurcharge.RuleName = requestedName;
            }
            await showtimes.ReplaceShowtimeRulesAsync(id, rules, keepSurcharges, ct);
            var after = keepSurcharges ? rules.Concat(surcharges).ToList() : rules;
            if (AuditDetails.Diff(before, PriceValues(after, [])) is { Count: > 0 } changes)
            {
                await LogAsync(actor, id, "ShowtimePriceChanged", changes, DateTime.UtcNow, ct);
                await showtimes.SaveAsync(ct);
            }
            await transaction.CommitAsync(ct);
        }

        return await RowAsync(id, ct);
    }

    public async Task<ManagerShowtimeRow> UpdateStatusAsync(int id, int actor, ManagerShowtimeStatusInput input, CancellationToken ct)
    {
        string status = input?.Status ?? string.Empty;
        if (status == ManagerShowtimeStatus.Cancelled && input?.DisruptionReason is not null)
            return await CancelDisruptedAsync(id, actor, input.DisruptionReason, ct);
        await using var transaction = await showtimes.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{id}", ct);
        var showtime = await showtimes.TrackedAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("showtime_not_found", "Không tìm thấy suất chiếu.");
        if (showtime.SalesStatus == status)
            return await RowAsync(id, ct);

        bool allowed = (showtime.SalesStatus, status) switch
        {
            (ManagerShowtimeStatus.Scheduled, ManagerShowtimeStatus.OnSale) => true,
            (ManagerShowtimeStatus.Scheduled, ManagerShowtimeStatus.Cancelled) => true,
            (ManagerShowtimeStatus.OnSale, ManagerShowtimeStatus.SalesClosed) => true,
            (ManagerShowtimeStatus.OnSale, ManagerShowtimeStatus.Cancelled) => true,
            (ManagerShowtimeStatus.SalesClosed, ManagerShowtimeStatus.OnSale) => true,
            (ManagerShowtimeStatus.SalesClosed, ManagerShowtimeStatus.Cancelled) => true,
            _ => false
        };
        if (!allowed)
            throw BusinessRuleException.Invalid("invalid_transition",
                $"Không thể chuyển suất từ \"{ManagerShowtimeStatus.Display(showtime.SalesStatus)}\" sang \"{ManagerShowtimeStatus.Display(status)}\".");

        DateTime now = DateTime.UtcNow;
        if (status == ManagerShowtimeStatus.OnSale)
        {
            if (showtime.StartsAtUtc <= now)
                throw new BusinessRuleException("showtime_started", "Suất đã bắt đầu, không thể mở bán.");
            int cutoff = await SalesCutoffAsync(ct);
            if (showtime.StartsAtUtc <= now.AddMinutes(cutoff))
                throw new BusinessRuleException("sales_cutoff", $"Đã quá giờ bán, chỉ mở bán được trước giờ chiếu hơn {cutoff} phút.");
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.MovieLicense:{showtime.MovieId}", ct);
            EnsureShowable(await showtimes.MovieAsync(showtime.MovieId, ct)
                ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim."),
                ReportService.LocalDate(showtime.StartsAtUtc));

            var prices = await PosTicketPricing.GetAsync(db, id, showtime.FormatCode, showtime.StartsAtUtc, ct);
            var missing = (await showtimes.SeatTypesAsync(id, ct)).Where(type => !prices.ContainsKey(type)).ToList();
            if (missing.Count > 0)
                throw new BusinessRuleException("price_missing",
                    $"Chưa có giá cho loại ghế: {string.Join(", ", missing.Select(SeatTypeName))}. Hãy cấu hình giá trước khi mở bán.");
        }

        if (status == ManagerShowtimeStatus.Cancelled)
            EnsureNotEnded(showtime, now);
        if (status == ManagerShowtimeStatus.Cancelled &&
            (await showtimes.HasActiveTicketsAsync(id, ct) || await showtimes.HasActiveHoldsAsync(id, now, ct)))
            throw new BusinessRuleException("showtime_has_tickets",
                "Suất đã có vé bán hoặc ghế đang được giữ. Hãy dừng bán và xử lý hoàn vé trước khi hủy.");

        await LogAsync(actor, id, status switch
        {
            ManagerShowtimeStatus.OnSale => "ShowtimeOnSale",
            ManagerShowtimeStatus.SalesClosed => "ShowtimeSalesClosed",
            _ => "ShowtimeCancelled"
        }, AuditDetails.Diff([("Trạng thái", ManagerShowtimeStatus.Display(showtime.SalesStatus))],
            [("Trạng thái", ManagerShowtimeStatus.Display(status))]), now, ct);
        showtime.SalesStatus = status;
        await showtimes.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return await RowAsync(id, ct);
    }

    private async Task<ManagerShowtimeRow> CancelDisruptedAsync(int id, int actor, string rawReason, CancellationToken ct)
    {
        string reason = rawReason.Trim();
        if (reason.Length is < 1 or > 400)
            throw BusinessRuleException.Invalid("disruption_reason", "Nhập lý do hủy suất (tối đa 400 ký tự).");

        var paidOrders = db.Orders.Where(o => o.ShowtimeId == id && o.Status == "Paid" && !o.PaymentNeedsReview);
        var orderIds = await paidOrders.Select(o => o.OrderId).OrderBy(orderId => orderId).ToArrayAsync(ct);
        await using var transaction = await showtimes.BeginTransactionAsync(ct);
        foreach (int orderId in orderIds)
            await PosOrderService.LockRefundAsync(db, orderId, ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{id}", ct);

        var showtime = await showtimes.TrackedAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("showtime_not_found", "Không tìm thấy suất chiếu.");
        var now = DateTime.UtcNow;
        bool alreadyCancelled = showtime.SalesStatus == ManagerShowtimeStatus.Cancelled;
        if (!alreadyCancelled)
            EnsureNotEnded(showtime, now);
        var orders = await paidOrders.Select(o => new { o.OrderId, o.TotalAmount }).ToArrayAsync(ct);
        if (orders.Any(o => !orderIds.Contains(o.OrderId)))
            throw new BusinessRuleException("showtime_orders_changed", "Suất vừa có thêm giao dịch. Tải lại và xác nhận hủy lần nữa.");

        await RefundPolicy.DisruptOrdersAsync(db,
            orders.Select(o => (o.OrderId, o.TotalAmount ?? 0, reason)).ToArray(), actor, now, ct);

        showtime.SalesStatus = ManagerShowtimeStatus.Cancelled;
        await db.ShowtimeSeats.Where(s => s.ShowtimeId == id && s.HeldByOrderId != null)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.HeldByOrderId, (int?)null)
                .SetProperty(s => s.HoldUntilUtc, (DateTime?)null), ct);
        await db.Orders.Where(o => o.ShowtimeId == id && o.Status == "Draft")
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, "Cancelled"), ct);
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = now, ActionCode = "ShowtimeDisrupted", EntityType = "Showtime",
            EntityKey = id.ToString(), DetailsJson = AuditDetails.Json(new { showtime = await DescribeAsync(id, ct), reason, orderIds })
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        if (!alreadyCancelled)
            ticketMail.ShowtimeCancelled(orders.Select(o => o.OrderId).ToArray(), reason);
        return await RowAsync(id, ct);
    }

    /// <summary>
    /// Tạo khoản hoàn cho các vé còn hiệu lực ở suất đã hủy, theo đúng quy tắc hủy suất nên hóa đơn đã có khoản hoàn
    /// thì không tạo thêm. Bắp nước mua thêm của hóa đơn cũng được hoàn.
    /// </summary>
    public async Task<AdminMissingRefundResult> RefundCancelledShowtimesAsync(int actor, CancellationToken ct)
    {
        var missing = RefundPolicy.MissingDisruptionRefunds(db).Select(ticket => ticket.OrderId).Distinct();
        var affected = db.Orders.Where(order => order.Status == "Paid" && !order.PaymentNeedsReview &&
            (missing.Contains(order.OrderId) || db.WebVnpayPayments.Any(payment => payment.State == "Paid" &&
                payment.AddOnOrderId == order.OrderId && missing.Contains(payment.OrderId))));
        var orderIds = await affected.Select(order => order.OrderId).OrderBy(id => id).ToArrayAsync(ct);
        if (orderIds.Length == 0)
            return new(0, 0);

        await using var transaction = await showtimes.BeginTransactionAsync(ct);
        foreach (int orderId in orderIds)
            await PosOrderService.LockRefundAsync(db, orderId, ct);
        // Đọc lại sau khi khóa: người khác có thể vừa tạo khoản hoàn cho cùng hóa đơn.
        var orders = await affected.Where(order => orderIds.Contains(order.OrderId))
            .Select(order => new { order.OrderId, order.TotalAmount }).ToArrayAsync(ct);
        var now = DateTime.UtcNow;
        var added = await RefundPolicy.DisruptOrdersAsync(db, orders.Select(order =>
            (order.OrderId, order.TotalAmount ?? 0, "Suất chiếu đã hủy. Bổ sung khoản hoàn còn thiếu.")).ToArray(), actor, now, ct);
        if (added.Length > 0)
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actor, OccurredAtUtc = now, ActionCode = "MissingRefundsCreated", EntityType = "RefundRequest",
                EntityKey = "Batch", DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    orderIds = added.Select(order => order.OrderId), total = added.Sum(order => order.Amount)
                })
            });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(added.Length, added.Sum(order => order.Amount));
    }

    /// <summary>Ghi nhật ký một thao tác của Quản lý trên suất, kèm tên phim, phòng và giờ để Admin nhận ra suất nào.</summary>
    private async Task LogAsync(int actor, int id, string action, List<AuditChange> changes, DateTime now, CancellationToken ct)
    {
        string showtime = await DescribeAsync(id, ct);
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = now, ActionCode = action, EntityType = "Showtime", EntityKey = id.ToString(),
            DetailsJson = changes.Count == 0 ? AuditDetails.Json(new { showtime }) : AuditDetails.Json(new { showtime, changes })
        });
    }

    private async Task<string> DescribeAsync(int id, CancellationToken ct) =>
        await showtimes.FactAsync(id, ct) is { } fact
            ? $"{fact.Movie} · {fact.Auditorium} · {fact.Format} · {Local(fact.StartsAtUtc):HH:mm dd/MM/yyyy}" : $"SC-{id}";

    /// <summary>Giá của suất; loại ghế chưa đặt giá riêng thì ghi giá chung đang áp dụng.</summary>
    private static (string, object?)[] PriceValues(List<TicketPriceRule> own, Dictionary<string, decimal> common)
    {
        object? Value(string seatType) => Base(own, seatType) is { } amount ? amount
            : Price(common, seatType) is { } shared ? $"{shared:#,##0} (giá chung)".Replace(',', '.') : null;
        return
        [
            ("Ghế thường (đ)", Value("Standard")), ("Ghế VIP (đ)", Value("VIP")), ("Ghế đôi (đ)", Value("Sweetbox")),
            ("Phụ thu (đ)", Surcharges(own).Sum(rule => rule.Amount)),
            ("Tên phụ thu", string.Join(", ", Surcharges(own).Select(rule => rule.RuleName)))
        ];
    }

    private static IOrderedEnumerable<TicketPriceRule> Surcharges(IEnumerable<TicketPriceRule> rules) =>
        rules.Where(rule => rule.RuleType == "Surcharge")
            .OrderByDescending(rule => rule.Priority).ThenBy(rule => rule.TicketPriceRuleId);

    /// <summary>Suất đã chiếu xong thì khách đã xem phim, nên không hủy để hoàn tiền được nữa.</summary>
    private static void EnsureNotEnded(Showtime showtime, DateTime now)
    {
        if (showtime.EndsAtUtc <= now)
            throw new BusinessRuleException("showtime_ended",
                $"Suất đã kết thúc lúc {Local(showtime.EndsAtUtc):HH:mm dd/MM}, không thể hủy.");
    }

    private static void EnsureRoomUsable(Auditorium room, string format)
    {
        if (!room.IsActive)
            throw new BusinessRuleException("room_inactive", "Phòng chiếu đang bảo trì.");
        if (format == "3D" && !room.Supports3D)
            throw new BusinessRuleException("room_no_3d", "Phòng này không hỗ trợ suất 3D.");
    }

    /// <summary>Giờ hoạt động Admin đặt ở Cấu hình rạp.</summary>
    private async Task<OperatingHours> HoursAsync(CancellationToken ct) =>
        await db.CinemaSettings.AsNoTracking().Select(settings => new { settings.OpensAtLocal, settings.ClosesAtLocal })
            .FirstOrDefaultAsync(ct) is { } row ? new(row.OpensAtLocal, row.ClosesAtLocal) : OperatingHours.Default;

    /// <summary>Suất sắp chiếu bắt đầu ngoài giờ hoạt động hiện tại (xếp trước khi Admin đổi giờ). Chỉ để cảnh báo.</summary>
    public async Task<List<ManagerUpcomingShowtime>> OutsideHoursAsync(CancellationToken ct)
    {
        var hours = await HoursAsync(ct);
        DateTime now = DateTime.UtcNow;
        var upcoming = db.Showtimes.Where(showtime => showtime.StartsAtUtc > now &&
            showtime.SalesStatus != ManagerShowtimeStatus.Cancelled);
        var starts = await upcoming.Select(showtime => new { showtime.ShowtimeId, showtime.StartsAtUtc }).ToListAsync(ct);
        int[] ids = starts.Where(row => !hours.CanStartAt(TimeOnly.FromDateTime(row.StartsAtUtc.Add(CinemaLocalTime.Offset))))
            .Select(row => row.ShowtimeId).ToArray();
        return ids.Length == 0 ? [] : await upcoming.Where(showtime => ids.Contains(showtime.ShowtimeId)).ToImpactListAsync(db, ct);
    }

    /// <summary>Phim được cấp phép, chưa ngừng chiếu, ngày chiếu từ ngày khởi chiếu và trong hạn bản quyền.</summary>
    private static void EnsureShowable(Movie movie, DateOnly day)
    {
        if (movie.LicenseStatus != AdminLicenseStatus.Approved)
            throw new BusinessRuleException("movie_not_licensed", "Phim chưa được Admin cấp phép chiếu.");
        if (movie.ReleaseStatus == ManagerMovieStatus.Stopped)
            throw new BusinessRuleException("movie_stopped", "Phim đã ngừng chiếu.");
        if (movie.ReleaseDate is not { } release)
            throw new BusinessRuleException("release_date_missing", "Phim chưa có ngày khởi chiếu. Admin cần nhập ngày khởi chiếu trước.");
        if (day < release)
            throw new BusinessRuleException("before_release", $"Phim khởi chiếu ngày {release:dd/MM/yyyy}, không xếp được suất trước ngày này.");
        if (day < movie.LicenseStartDate || day > movie.LicenseEndDate)
            throw new BusinessRuleException("license_window", "Ngày chiếu nằm ngoài thời hạn bản quyền của phim.");
    }

    private async Task EnsureNoOverlapAsync(int roomId, DateTime startsAt, DateTime busyUntil, int? excludeId,
        CancellationToken ct)
    {
        var conflict = await showtimes.FindOverlapAsync(roomId, startsAt, busyUntil, excludeId, ct);
        if (conflict is not null)
        {
            string from = Local(conflict.StartsAtUtc).ToString("dd/MM HH:mm");
            string to = Local(conflict.BusyUntilUtc).ToString("HH:mm");
            throw new BusinessRuleException("showtime_overlap",
                $"Trùng lịch với suất \"{conflict.Movie}\" ({from} - {to}, đã gồm {CleanupMinutes} phút dọn phòng).");
        }
    }

    private async Task<ManagerShowtimeRow> RowAsync(int id, CancellationToken ct)
    {
        var fact = await showtimes.FactAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("showtime_not_found", "Không tìm thấy suất chiếu.");
        return (await RowsAsync(new List<ShowtimeFact> { fact }, ct))[0];
    }

    private async Task<List<ManagerShowtimeRow>> RowsAsync(List<ShowtimeFact> facts, CancellationToken ct)
    {
        var ids = facts.Select(fact => fact.Id).ToArray();
        var rules = (await showtimes.ShowtimeRulesAsync(ids, ct)).ToLookup(rule => rule.ShowtimeId!.Value);
        int cutoff = await SalesCutoffAsync(ct);
        var rows = new List<ManagerShowtimeRow>(facts.Count);
        foreach (var fact in facts)
        {
            // Giá thực thu giống hệt POS: dùng chung bộ tính giá PosTicketPricing.
            var prices = await PosTicketPricing.GetAsync(db, fact.Id, fact.Format, fact.StartsAtUtc, ct);
            var own = rules[fact.Id].ToList();
            var surcharges = Surcharges(own).ToArray();
            rows.Add(new ManagerShowtimeRow(fact.Id, $"SC-{fact.Id}", fact.AuditoriumId, fact.Auditorium,
                fact.MovieId, fact.Movie, fact.Format, Local(fact.StartsAtUtc), Local(fact.EndsAtUtc),
                Local(fact.BusyUntilUtc), fact.SalesStatus, fact.SoldTickets, fact.TotalSeats,
                Price(prices, "Standard"), Price(prices, "VIP"), Price(prices, "Sweetbox"),
                Base(own, "Standard"), Base(own, "VIP"), Base(own, "Sweetbox"),
                surcharges.Sum(rule => rule.Amount), Local(fact.StartsAtUtc.AddMinutes(-cutoff)),
                surcharges.FirstOrDefault()?.RuleName));
        }

        return rows;
    }

    /// <summary>Số phút ngừng bán trước giờ chiếu theo Chính sách rạp, cùng giá trị quầy và web đang dùng.</summary>
    private async Task<int> SalesCutoffAsync(CancellationToken ct) =>
        await db.CinemaSettings.Select(settings => (int?)settings.SalesCutoffMinutes).FirstOrDefaultAsync(ct) ?? CinemaSetting.DefaultSalesCutoffMinutes;

    private static TicketPriceRule BaseRule(int showtimeId, string seatType, string name, decimal amount) => new()
    {
        ShowtimeId = showtimeId, RuleName = name, RuleType = "Base", SeatType = seatType, DayType = "Any",
        Amount = amount, Priority = 0, IsActive = true
    };

    private static decimal? Price(Dictionary<string, decimal> prices, string seatType) =>
        prices.TryGetValue(seatType, out decimal price) ? price : null;

    private static decimal? Base(IEnumerable<TicketPriceRule> rules, string seatType) =>
        rules.Where(rule => rule.RuleType == "Base" && rule.SeatType == seatType)
            .OrderByDescending(rule => rule.Priority).ThenByDescending(rule => rule.TicketPriceRuleId)
            .Select(rule => (decimal?)rule.Amount).FirstOrDefault();

    private static string SeatTypeName(string seatType) => seatType switch
    {
        "Standard" => "Thường",
        "VIP" => "VIP",
        "Sweetbox" => "Đôi",
        _ => seatType
    };

    private static DateTimeOffset Local(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);

    // 51100: trigger TR_Showtimes_NoOverlap. 2601/2627: chỉ mục duy nhất phòng + giờ bắt đầu.
    private static bool IsOverlap(DbUpdateException ex) =>
        (ex.InnerException as SqlException)?.Number is 51100 or 2601 or 2627;
}
