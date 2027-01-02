using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using static Cinema.Shared.DTOs.PosTicketScanStatus;

namespace Cinema.BLL.Services;

public sealed class PosCheckInService(CinemaDbContext db, CustomerSettingsService settingsService, ITicketMailQueue ticketMail)
{
    private const int HistoryPageSize = 15;
    private const int MaxSubsetSearch = 12;
    private const string UndoneNote = "Đã hoàn tác";

    public async Task<IReadOnlyList<PosCheckInSession>> GetSessionsAsync(CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        var localNow = LocalTime(now);
        DateTime endOfDay = new DateTimeOffset(localNow.Date.AddDays(1), CinemaLocalTime.Offset).UtcDateTime;
        var openingHorizon = now.AddMinutes(settings.GateOpensBeforeMinutes).AddSeconds(1);
        DateTime horizon = endOfDay > openingHorizon ? endOfDay : openingHorizon;
        var sessions = await ProjectSessions(db.Showtimes.AsNoTracking().Where(showtime =>
            showtime.EndsAtUtc > now && showtime.StartsAtUtc < horizon &&
            showtime.SalesStatus != "Cancelled" && showtime.Auditorium.IsActive)).ToListAsync(ct);

        return sessions.OrderBy(session => session.StartsAtUtc).ThenBy(session => session.ShowtimeId)
            .Select(session => session.ToDto(settings)).ToArray();
    }

    public async Task<PosTicketScanResult?> CheckAsync(int showtimeId, int employeeId, string code, CancellationToken ct)
    {
        var session = await FindSessionAsync(showtimeId, ct);
        if (session is null)
            return null;

        IQueryable<Ticket> tickets = db.Tickets.AsNoTracking();
        bool group = code.Length == 67 && code.StartsWith("G:", StringComparison.OrdinalIgnoreCase);
        var ticket = Guid.TryParse(group ? code.Substring(2, 32) : code, out var token)
            ? await tickets.SingleOrDefaultAsync(ticket => ticket.QrToken == token, ct) : null;
        ticket ??= await tickets.SingleOrDefaultAsync(ticket => ticket.TicketCode == code, ct);

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        var groupTickets = group && ticket is not null ? await FindGroupAsync(ticket, set =>
            OrderTicketQr.Create(set).Equals(code, StringComparison.OrdinalIgnoreCase), ct) : null;
        var waiting = groupTickets?.Where(item => item.CheckedInAtUtc is null).ToList();
        // Người đầu nhóm có thể đã vào trước, nên xét theo một vé còn chưa vào.
        ticket = waiting?.FirstOrDefault() ?? ticket;

        var result = await EvaluateAsync(session, ticket, settings, ct);
        if (!group || ticket is null)
            return await SaveScanAsync(session.ToDto(settings), employeeId, ticket, code, result, ct);
        if (groupTickets is null || waiting is null)
            return result.Status != Valid
                ? await SaveScanAsync(session.ToDto(settings), employeeId, ticket, code, result, ct)
                : await SaveScanAsync(session.ToDto(settings), employeeId, null, ticket.TicketCode,
                    (NotFound, "Mã nhóm không khớp với các vé còn hiệu lực. Kiểm tra lại tại quầy."), ct);

        if (result.Status == AlreadyUsed)
            result.Detail = $"Cả {groupTickets.Count} vé trong mã nhóm này đã qua cổng.";
        else if (result.Status == Valid)
            result.Detail = waiting.Count == 1 ? $"Ghế cuối cùng chưa vào trong nhóm {groupTickets.Count} vé."
                : $"Còn {waiting.Count}/{groupTickets.Count} vé chưa vào. Bỏ chọn ghế của khách chưa đến.";
        return await SaveScanAsync(session.ToDto(settings), employeeId, ticket, code, result, ct,
            result.Status == Valid && waiting.Count > 1 ? waiting : null);
    }

    /// <param name="ticketIds">Các vé trong nhóm vào cổng lượt này; null nghĩa là mọi vé của lượt quét.</param>
    public async Task<PosTicketScanResult?> ConfirmAsync(int showtimeId, int employeeId, long verificationId,
        IReadOnlyCollection<int>? ticketIds, CancellationToken ct)
    {
        var logQuery = db.TicketScanLogs.Where(log => log.TicketScanLogId == verificationId &&
            log.GateShowtimeId == showtimeId && log.EmployeeUserId == employeeId);
        var verification = await logQuery.AsNoTracking().SingleOrDefaultAsync(ct);
        if (verification?.TicketId is not int ticketId)
            return null;

        if (IsUndone(verification.ResultCode, verification.Note))
            throw new PosPaymentException("scan_undone", "Lượt quét này đã được hoàn tác. Hãy quét lại mã vé.");

        var session = await FindSessionAsync(showtimeId, ct);
        if (session is null)
            return null;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);

        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(ticket => ticket.TicketId == ticketId, ct);
        if (verification.ResultCode != Valid)
            return ToResult(verification, session.ToDto(settings), ticket,
                admitted: verification.ResultCode == Admitted ? [verificationId] : null);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (ticket is not null)
        {
            await PosOrderService.LockRefundAsync(db, ticket.OrderId, ct);
            ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(item => item.TicketId == ticketId, ct);
        }
        bool isGroup = ticket is not null && verification.ScanInput.StartsWith("GROUP:", StringComparison.Ordinal);
        var scanned = isGroup ? await FindGroupAsync(ticket!, set => GroupMarker(set) == verification.ScanInput, ct) : null;
        var batch = scanned;
        if (scanned is not null && ticketIds is not null)
        {
            batch = scanned.Where(item => ticketIds.Contains(item.TicketId)).ToList();
            if (batch.Count == 0 || batch.Count != ticketIds.Distinct().Count())
                throw new PosPaymentException("invalid_seats", "Chọn ít nhất một ghế trong nhóm vừa quét.");
        }
        if (batch is not null)
        {
            ticket = batch[0];
            ticketId = ticket.TicketId;
        }

        var evaluation = await EvaluateAsync(session, ticket, settings, ct);
        if (isGroup && batch is null && evaluation.Status == Valid)
            evaluation = (AlreadyUsed, "Danh sách vé đã thay đổi. Vui lòng kiểm tra lại tại quầy.");
        else if (batch?.Where(item => item.CheckedInAtUtc is not null).Select(item => item.SeatCodeAtSale).ToArray() is { Length: > 0 } used &&
            evaluation.Status is Valid or AlreadyUsed)
            evaluation = (AlreadyUsed, $"Ghế {string.Join(", ", used)} vừa qua cổng ở lượt khác. Quét lại mã để chọn ghế còn lại.");
        int[] ids = batch?.Select(t => t.TicketId).ToArray() ?? [ticketId];
        var admittedScans = new List<TicketScanLog>();
        if (evaluation.Status == Valid)
        {
            bool closeEarly = settings.GateClosesAfterStartMinutes.HasValue;
            int earlyClose = settings.GateClosesAfterStartMinutes.GetValueOrDefault();
            int updated = await db.Tickets.Where(ticket => ids.Contains(ticket.TicketId) &&
                    ticket.ShowtimeId == showtimeId && ticket.CheckedInAtUtc == null && ticket.CancelledAtUtc == null &&
                    !ticket.OrderNavigation.PaymentNeedsReview &&
                    db.Showtimes.Any(showtime => showtime.ShowtimeId == showtimeId && showtime.SalesStatus != "Cancelled" &&
                        showtime.Auditorium.IsActive && showtime.EndsAtUtc > DateTime.UtcNow &&
                        DateTime.UtcNow >= showtime.StartsAtUtc.AddMinutes(-settings.GateOpensBeforeMinutes) &&
                        (!closeEarly || DateTime.UtcNow < showtime.StartsAtUtc.AddMinutes(earlyClose))))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(ticket => ticket.CheckedInAtUtc, ticket => (DateTime?)DateTime.UtcNow)
                    .SetProperty(ticket => ticket.CheckedInByUserId, (int?)employeeId), ct);

            if (updated == ids.Length)
            {
                int later = scanned?.Count(item => item.CheckedInAtUtc is null && !ids.Contains(item.TicketId)) ?? 0;
                evaluation = (Admitted, $"Đã xác nhận {updated} vé qua cổng." +
                    (later > 0 ? $" Còn {later} vé chưa vào, khách đến sau dùng lại mã này." : ""));
                if (batch is not null)
                {
                    admittedScans.AddRange(batch.Where(t => t.TicketId != ticketId).Select(other => new TicketScanLog
                    {
                        GateShowtimeId = showtimeId, EmployeeUserId = employeeId, TicketId = other.TicketId,
                        ScanInput = other.TicketCode, ResultCode = Admitted, Note = evaluation.Detail
                    }));
                    db.TicketScanLogs.AddRange(admittedScans);
                    await db.SaveChangesAsync(ct);
                }
            }
            else
            {
                if (updated > 0)
                    throw new DbUpdateConcurrencyException("Group changed during check-in.");
                ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(ticket => ticket.TicketId == ticketId, ct);
                session = await FindSessionAsync(showtimeId, ct) ?? session;
                evaluation = await EvaluateAsync(session, ticket, settings, ct);
                if (evaluation.Status == Valid)
                    throw new DbUpdateConcurrencyException("Check-in conditions changed during confirmation.");
            }
        }

        int logged = await logQuery.Where(log => log.ResultCode == Valid).ExecuteUpdateAsync(update => update
            .SetProperty(log => log.TicketId, (int?)ticketId)
            .SetProperty(log => log.ResultCode, evaluation.Status)
            .SetProperty(log => log.Note, evaluation.Detail), ct);
        if (logged == 0 && evaluation.Status == Admitted)
            throw new DbUpdateConcurrencyException("Verification changed during confirmation.");

        verification = await logQuery.AsNoTracking().SingleAsync(ct);
        await transaction.CommitAsync(ct);
        long[]? admittedIds = verification.ResultCode == Admitted
            ? [verificationId, .. admittedScans.Select(log => log.TicketScanLogId)] : null;
        if (evaluation.Status == Admitted && admittedIds is not null)
            ticketMail.TicketsCheckedIn(admittedIds);
        session = await FindSessionAsync(showtimeId, ct) ?? session;
        return ToResult(verification, session.ToDto(settings), ticket, batch, admittedIds);
    }

    /// <summary>
    /// Nhân viên bấm nhầm thì trả vé về "chưa vào" trong vài phút, khi cổng còn mở.
    /// Lượt quét cũ vẫn nằm trong nhật ký và được ghi chú là đã hoàn tác.
    /// </summary>
    public async Task<PosCheckInSession?> UndoAsync(int showtimeId, int employeeId, PosCheckInUndoRequest input,
        CancellationToken ct)
    {
        string? reason = input.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > PosCheckInUndo.MaxReasonLength)
            throw new PosPaymentException("invalid_reason",
                $"Nhập lý do hoàn tác, tối đa {PosCheckInUndo.MaxReasonLength} ký tự.");
        long[] scanIds = input.ScanIds?.Distinct().ToArray() ?? [];
        if (scanIds.Length is 0 or > 200)
            throw new PosPaymentException("invalid_scans", "Chọn lượt qua cổng cần hoàn tác.");

        var session = await FindSessionAsync(showtimeId, ct);
        if (session is null)
            return null;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        var scans = db.TicketScanLogs.Where(log => scanIds.Contains(log.TicketScanLogId) &&
            log.GateShowtimeId == showtimeId && log.EmployeeUserId == employeeId && log.TicketId != null &&
            log.ResultCode == Admitted);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (int orderId in await scans.Select(log => log.Ticket.OrderId).Distinct().OrderBy(id => id).ToListAsync(ct))
            await PosOrderService.LockRefundAsync(db, orderId, ct);

        var admitted = await scans.AsNoTracking().Select(log => new
        {
            log.Ticket.TicketId, log.Ticket.TicketCode, log.Ticket.SeatCodeAtSale, log.Ticket.CheckedInAtUtc
        }).ToListAsync(ct);
        if (admitted.Count != scanIds.Length || admitted.Any(ticket => ticket.CheckedInAtUtc is null))
            throw new PosPaymentException("undo_unavailable",
                "Lượt này đã được hoàn tác hoặc do nhân viên khác xác nhận. Hãy tải lại nhật ký.");
        var now = DateTime.UtcNow;
        if (!session.IsAvailable || !PosCheckInGate.IsOpen(LocalTime(now), session.ToDto(settings)))
            throw new PosPaymentException("gate_closed", "Cổng soát vé đã đóng nên không hoàn tác được.");
        if (admitted.Any(ticket => now > UndoDeadline(ticket.CheckedInAtUtc!.Value)))
            throw new PosPaymentException("undo_expired",
                $"Đã quá {PosCheckInUndo.WindowMinutes} phút sau khi xác nhận nên không hoàn tác được.");

        // Mỗi vé chỉ có một lượt "đã qua cổng", nên lượt cũ trở về "hợp lệ" để vé còn xác nhận lại được.
        string note = $"{UndoneNote} lúc {LocalTime(now):HH:mm}: {reason}";
        await scans.ExecuteUpdateAsync(update => update
            .SetProperty(log => log.ResultCode, Valid)
            .SetProperty(log => log.Note, note), ct);
        int[] ticketIds = admitted.Select(ticket => ticket.TicketId).ToArray();
        int reverted = await db.Tickets.Where(ticket => ticketIds.Contains(ticket.TicketId) && ticket.CheckedInAtUtc != null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(ticket => ticket.CheckedInAtUtc, (DateTime?)null)
                .SetProperty(ticket => ticket.CheckedInByUserId, (int?)null), ct);
        if (reverted != ticketIds.Length)
            throw new DbUpdateConcurrencyException("Check-in changed during undo.");

        db.AuditLogs.AddRange(admitted.Select(ticket => new AuditLog
        {
            ActorUserId = employeeId, EntityType = "Ticket", EntityKey = ticket.TicketCode,
            ActionCode = "TicketCheckInUndone", OccurredAtUtc = now,
            DetailsJson = AuditDetails.Json(new
            {
                showtime = $"{session.MovieTitle} · {session.AuditoriumName} · {LocalTime(session.StartsAtUtc):HH:mm dd/MM/yyyy}",
                seats = ticket.SeatCodeAtSale,
                checkedInAt = LocalTime(ticket.CheckedInAtUtc!.Value).ToString("HH:mm:ss dd/MM/yyyy"),
                reason
            })
        }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (await FindSessionAsync(showtimeId, ct) ?? session).ToDto(settings);
    }

    private static bool IsUndone(string status, string? note) =>
        status == Valid && note?.StartsWith(UndoneNote, StringComparison.Ordinal) == true;

    private static DateTime UndoDeadline(DateTime checkedInAtUtc) => checkedInAtUtc.AddMinutes(PosCheckInUndo.WindowMinutes);

    public async Task<PosScanHistoryPage?> GetHistoryAsync(int showtimeId, int employeeId, int page, PosScanHistoryFilter filter,
        string? search, CancellationToken ct)
    {
        var session = await FindSessionAsync(showtimeId, ct);
        if (session is null)
            return null;

        var logs = db.TicketScanLogs.AsNoTracking().Where(log => log.GateShowtimeId == showtimeId);
        var rejected = logs.Where(log => log.ResultCode != Valid && log.ResultCode != Admitted);
        int rejectedCount = await rejected.CountAsync(ct);
        logs = filter switch
        {
            PosScanHistoryFilter.Admitted => logs.Where(log => log.ResultCode == Admitted),
            PosScanHistoryFilter.Rejected => rejected,
            _ => logs
        };
        if (!string.IsNullOrWhiteSpace(search))
            logs = logs.Where(log => log.TicketId != null &&
                (log.Ticket.TicketCode.Contains(search) || log.Ticket.SeatCodeAtSale.Contains(search)));

        int count = await logs.CountAsync(ct);
        int pageCount = Math.Max(1, (int)Math.Ceiling((double)count / HistoryPageSize));
        page = Math.Clamp(page, 1, pageCount);
        var entries = await logs.OrderByDescending(log => log.TicketScanLogId)
            .Skip((page - 1) * HistoryPageSize).Take(HistoryPageSize)
            .Select(log => new
            {
                log.TicketScanLogId,
                log.ScannedAtUtc,
                log.EmployeeUserId,
                CheckedInAtUtc = log.TicketId == null ? null : log.Ticket.CheckedInAtUtc,
                TicketCode = log.TicketId == null ? null : log.Ticket.TicketCode,
                Seat = log.TicketId == null ? null : log.Ticket.SeatCodeAtSale,
                SeatType = log.TicketId == null ? null : log.Ticket.SeatTypeAtSale,
                log.EmployeeUser.DisplayName,
                log.ResultCode,
                log.Note
            }).ToListAsync(ct);

        var gate = session.ToDto(await settingsService.GetEffectiveSettingsAsync(ct));
        var now = DateTime.UtcNow;
        bool canUndo = session.IsAvailable && PosCheckInGate.IsOpen(LocalTime(now), gate);
        return new(gate, rejectedCount, page, pageCount, count, entries.Select(entry =>
        {
            bool undone = IsUndone(entry.ResultCode, entry.Note);
            return new PosScanHistoryEntry(LocalTime(entry.ScannedAtUtc), entry.TicketCode,
                entry.Seat, entry.SeatType, entry.DisplayName, undone ? Undone : entry.ResultCode, entry.Note, entry.TicketScanLogId,
                canUndo && entry.ResultCode == Admitted && entry.EmployeeUserId == employeeId &&
                    entry.CheckedInAtUtc is DateTime checkedInAt && now <= UndoDeadline(checkedInAt));
        }).ToArray());
    }

    /// <summary>
    /// Tìm nhóm vé mà mã được tạo cho. Mã in trên vé gồm cả đơn, còn mã xem lại trên web chỉ gồm các vé
    /// chưa vào lúc đó, nên cả hai vẫn dùng được sau khi vài người trong nhóm đã vào.
    /// </summary>
    private async Task<List<Ticket>?> FindGroupAsync(Ticket anchor, Func<IEnumerable<Guid>, bool> matches, CancellationToken ct)
    {
        var tickets = await db.Tickets.AsNoTracking().Where(t => t.OrderId == anchor.OrderId &&
            t.ShowtimeId == anchor.ShowtimeId && t.CancelledAtUtc == null).ToListAsync(ct);
        return PossibleGroups(tickets).FirstOrDefault(set => set.Count > 1 && matches(set.Select(t => t.QrToken)))?
            .OrderBy(t => t.SeatCodeAtSale.Length).ThenBy(t => t.SeatCodeAtSale, StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<List<Ticket>> PossibleGroups(List<Ticket> tickets)
    {
        yield return tickets;
        foreach (var time in tickets.Select(t => t.CheckedInAtUtc).OfType<DateTime>().Distinct().Order())
            yield return tickets.Where(t => t.CheckedInAtUtc is null || t.CheckedInAtUtc > time).ToList();
        // Sau khi hoàn tác, thứ tự vào cổng không còn đủ để suy ra nhóm, nên thử mọi nhóm con của đơn nhỏ.
        if (tickets.Count <= MaxSubsetSearch)
        {
            for (int mask = (1 << tickets.Count) - 2; mask > 0; mask--)
                yield return tickets.Where((_, index) => (mask & 1 << index) != 0).ToList();
        }
    }

    private static string GroupMarker(IEnumerable<Guid> tokens) => "GROUP:" + OrderTicketQr.Create(tokens)[^32..];

    private async Task<PosTicketScanResult> SaveScanAsync(PosCheckInSession session, int employeeId, Ticket? ticket,
        string input, (string Status, string Detail) result, CancellationToken ct, List<Ticket>? batch = null)
    {
        var log = new TicketScanLog
        {
            GateShowtimeId = session.ShowtimeId,
            EmployeeUserId = employeeId,
            TicketId = ticket?.TicketId,
            ScanInput = batch is null ? ticket?.TicketCode ?? input : GroupMarker(batch.Select(t => t.QrToken)),
            ResultCode = result.Status,
            Note = result.Detail
        };
        db.TicketScanLogs.Add(log);
        await db.SaveChangesAsync(ct);
        return ToResult(log, session, ticket, batch);
    }

    private static PosTicketScanResult ToResult(TicketScanLog log, PosCheckInSession session, Ticket? ticket,
        List<Ticket>? batch = null, IReadOnlyList<long>? admitted = null) =>
        new(log.ResultCode, log.Note ?? string.Empty, batch is null ? ticket?.SeatCodeAtSale :
            string.Join(", ", batch.Select(t => t.SeatCodeAtSale)),
            log.ResultCode == Valid ? log.TicketScanLogId : null, session,
            log.ResultCode == Valid ? batch?.Select(t => new PosGroupSeat(t.TicketId, t.SeatCodeAtSale)).ToArray() : null,
            admitted);

    private async Task<(string Status, string Detail)> EvaluateAsync(SessionData session, Ticket? ticket,
        CustomerCinemaSettingsDto settings, CancellationToken ct)
    {
        if (ticket is null)
            return (NotFound, "Không tìm thấy vé. Kiểm tra lại mã vé hoặc quét lại mã QR.");
        if (ticket.ShowtimeId != session.ShowtimeId)
            return (WrongShowtime, "Vé thuộc suất chiếu khác. Kiểm tra giờ chiếu và phòng in trên vé.");
        if (ticket.CancelledAtUtc is not null)
            return (Cancelled, "Vé đã bị hủy.");
        if (await db.Orders.AnyAsync(order => order.OrderId == ticket.OrderId && order.PaymentNeedsReview, ct))
            return (NotInWindow, "Thanh toán của vé đang chờ đối soát. Vui lòng liên hệ quản lý.");
        if (ticket.CheckedInAtUtc is DateTime checkedInAt)
            return (AlreadyUsed, $"Vé đã qua cổng lúc {LocalTime(checkedInAt):HH:mm dd/MM}.");
        DateTime now = DateTime.UtcNow;
        if (!session.IsAvailable)
            return (NotInWindow, "Suất chiếu hiện không nhận khách.");
        if (await db.RefundRequests.AnyAsync(request => request.OrderId == ticket.OrderId && request.IsDisruption &&
            (request.Status == PosRefundStatus.Pending || request.Status == PosRefundStatus.Approved), ct))
            return (RefundHeld, "Hóa đơn có ghế bị rạp khóa, đang chờ hoàn 100%. Mời khách ra quầy để nhận hoàn tiền hoặc đặt lại.");
        if (await db.RefundRequests.AnyAsync(request =>
            request.OrderId == ticket.OrderId && request.Status == PosRefundStatus.Approved, ct))
            return (RefundHeld, "Quản lý đã duyệt hoàn tiền. Vé đang tạm khóa để chờ thực chi.");
        if (await db.RefundRequests.AnyAsync(request =>
            request.OrderId == ticket.OrderId && request.Status == PosRefundStatus.Pending, ct))
            return (RefundHeld, "Vé đang chờ duyệt hoàn tiền. Khách muốn vào xem thì bấm Rút yêu cầu ở trang Tra cứu trên web, hoặc nhờ Quản lý từ chối yêu cầu.");
        var gate = session.ToDto(settings);
        if (PosCheckInGate.IsOpen(LocalTime(now), gate))
            return (Valid, "Vé đúng suất và chưa qua cổng. Xác nhận khi khách vào.");
        if (LocalTime(now) >= gate.GateClosesAt)
            return (NotInWindow, "Cổng soát vé đã đóng.");
        return (NotInWindow, $"Cổng sẽ mở lúc {gate.GateOpensAt:HH:mm}.");
    }

    private Task<SessionData?> FindSessionAsync(int showtimeId, CancellationToken ct) =>
        ProjectSessions(db.Showtimes.AsNoTracking().Where(showtime => showtime.ShowtimeId == showtimeId))
            .SingleOrDefaultAsync(ct);

    private IQueryable<SessionData> ProjectSessions(IQueryable<Showtime> showtimes) =>
        showtimes.Select(showtime => new SessionData(showtime.ShowtimeId, showtime.AuditoriumId,
            showtime.Auditorium.AuditoriumName, showtime.Movie.Title, showtime.Movie.AgeRating,
            showtime.StartsAtUtc, showtime.EndsAtUtc, showtime.SalesStatus != "Cancelled" && showtime.Auditorium.IsActive,
            db.Tickets.Count(ticket => ticket.ShowtimeId == showtime.ShowtimeId && ticket.CancelledAtUtc == null &&
                !ticket.OrderNavigation.PaymentNeedsReview),
            db.Tickets.Count(ticket => ticket.ShowtimeId == showtime.ShowtimeId && ticket.CheckedInAtUtc != null)));

    private static DateTimeOffset LocalTime(DateTime utc) =>
        new DateTimeOffset(utc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);

    private sealed record SessionData(int ShowtimeId, int AuditoriumId, string AuditoriumName, string MovieTitle,
        string AgeRating, DateTime StartsAtUtc, DateTime EndsAtUtc, bool IsAvailable, int SoldCount, int AdmittedCount)
    {
        public PosCheckInSession ToDto(CustomerCinemaSettingsDto settings)
        {
            var start = LocalTime(StartsAtUtc);
            var end = LocalTime(EndsAtUtc);
            var cutoff = GateWindow.ClosesAt(StartsAtUtc, EndsAtUtc, settings.GateClosesAfterStartMinutes);
            return new(ShowtimeId, AuditoriumId, AuditoriumName, MovieTitle, AgeRating,
                start, end, SoldCount, AdmittedCount, start.AddMinutes(-settings.GateOpensBeforeMinutes),
                LocalTime(cutoff));
        }
    }
}
