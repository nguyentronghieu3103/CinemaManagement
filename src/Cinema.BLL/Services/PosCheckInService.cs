using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using static Cinema.Shared.DTOs.PosTicketScanStatus;

namespace Cinema.BLL.Services;

public sealed class PosCheckInService(CinemaDbContext db, CustomerSettingsService settingsService)
{
    private const int HistoryPageSize = 15;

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
        var result = await EvaluateAsync(session, ticket, settings, ct);
        if (!group || ticket is null || result.Status != Valid)
            return await SaveScanAsync(session.ToDto(settings), employeeId, ticket, code, result, ct);

        var batch = await RemainingAsync(ticket, ct);
        if (batch.Count < 2 || !OrderTicketQr.Create(batch.Select(t => t.QrToken)).Equals(code, StringComparison.OrdinalIgnoreCase))
            return await SaveScanAsync(session.ToDto(settings), employeeId, null, ticket.TicketCode,
                (NotFound, "Mã nhóm không khớp với các vé còn hiệu lực. Kiểm tra lại tại quầy."), ct);
        return await SaveScanAsync(session.ToDto(settings), employeeId, ticket, code,
            (Valid, $"Xác nhận cho cả nhóm {batch.Count} vé qua cổng."), ct, batch);
    }

    public async Task<PosTicketScanResult?> ConfirmAsync(int showtimeId, int employeeId, long verificationId,
        CancellationToken ct)
    {
        var logQuery = db.TicketScanLogs.Where(log => log.TicketScanLogId == verificationId &&
            log.GateShowtimeId == showtimeId && log.EmployeeUserId == employeeId);
        var verification = await logQuery.AsNoTracking().SingleOrDefaultAsync(ct);
        if (verification?.TicketId is not int ticketId)
            return null;

        var session = await FindSessionAsync(showtimeId, ct);
        if (session is null)
            return null;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);

        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(ticket => ticket.TicketId == ticketId, ct);
        if (verification.ResultCode != Valid)
            return ToResult(verification, session.ToDto(settings), ticket);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (ticket is not null)
        {
            await PosOrderService.LockRefundAsync(db, ticket.OrderId, ct);
            ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(item => item.TicketId == ticketId, ct);
        }
        var evaluation = await EvaluateAsync(session, ticket, settings, ct);
        List<Ticket>? batch = null;
        if (evaluation.Status == Valid && verification.ScanInput.StartsWith("GROUP:", StringComparison.Ordinal))
        {
            batch = await RemainingAsync(ticket!, ct);
            if (batch.Count < 2 || GroupMarker(batch) != verification.ScanInput)
                evaluation = (AlreadyUsed, "Danh sách vé đã thay đổi. Vui lòng kiểm tra lại tại quầy.");
        }
        int[] ids = batch?.Select(t => t.TicketId).ToArray() ?? [ticketId];
        if (evaluation.Status == Valid)
        {
            int updated = await db.Tickets.Where(ticket => ids.Contains(ticket.TicketId) &&
                    ticket.ShowtimeId == showtimeId && ticket.CheckedInAtUtc == null && ticket.CancelledAtUtc == null &&
                    !ticket.OrderNavigation.PaymentNeedsReview &&
                    db.Showtimes.Any(showtime => showtime.ShowtimeId == showtimeId && showtime.SalesStatus != "Cancelled" &&
                        showtime.Auditorium.IsActive && showtime.EndsAtUtc > DateTime.UtcNow &&
                        DateTime.UtcNow >= showtime.StartsAtUtc.AddMinutes(-settings.GateOpensBeforeMinutes) &&
                        DateTime.UtcNow < showtime.StartsAtUtc.AddMinutes(settings.GateClosesAfterStartMinutes)))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(ticket => ticket.CheckedInAtUtc, ticket => (DateTime?)DateTime.UtcNow)
                    .SetProperty(ticket => ticket.CheckedInByUserId, (int?)employeeId), ct);

            if (updated == ids.Length)
            {
                evaluation = (Admitted, $"Đã xác nhận {updated} vé qua cổng.");
                if (batch is not null)
                {
                    foreach (var other in batch.Where(t => t.TicketId != ticketId))
                        db.TicketScanLogs.Add(new TicketScanLog
                        {
                            GateShowtimeId = showtimeId, EmployeeUserId = employeeId, TicketId = other.TicketId,
                            ScanInput = other.TicketCode, ResultCode = Admitted, Note = evaluation.Detail
                        });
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
            .SetProperty(log => log.ResultCode, evaluation.Status)
            .SetProperty(log => log.Note, evaluation.Detail), ct);
        if (logged == 0 && evaluation.Status == Admitted)
            throw new DbUpdateConcurrencyException("Verification changed during confirmation.");

        verification = await logQuery.AsNoTracking().SingleAsync(ct);
        await transaction.CommitAsync(ct);
        session = await FindSessionAsync(showtimeId, ct) ?? session;
        return ToResult(verification, session.ToDto(settings), ticket, batch);
    }

    public async Task<PosScanHistoryPage?> GetHistoryAsync(int showtimeId, int page, PosScanHistoryFilter filter,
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
                log.ScannedAtUtc,
                TicketCode = log.TicketId == null ? null : log.Ticket.TicketCode,
                Seat = log.TicketId == null ? null : log.Ticket.SeatCodeAtSale,
                SeatType = log.TicketId == null ? null : log.Ticket.SeatTypeAtSale,
                log.EmployeeUser.DisplayName,
                log.ResultCode,
                log.Note
            }).ToListAsync(ct);

        return new(session.ToDto(await settingsService.GetEffectiveSettingsAsync(ct)), rejectedCount, page, pageCount, count,
            entries.Select(entry => new PosScanHistoryEntry(LocalTime(entry.ScannedAtUtc), entry.TicketCode,
                entry.Seat, entry.SeatType, entry.DisplayName, entry.ResultCode, entry.Note)).ToArray());
    }

    private Task<List<Ticket>> RemainingAsync(Ticket anchor, CancellationToken ct) =>
        db.Tickets.AsNoTracking().Where(t => t.OrderId == anchor.OrderId && t.ShowtimeId == anchor.ShowtimeId &&
            t.CancelledAtUtc == null && t.CheckedInAtUtc == null).OrderBy(t => t.SeatCodeAtSale).ToListAsync(ct);

    private static string GroupMarker(List<Ticket> batch) =>
        "GROUP:" + OrderTicketQr.Create(batch.Select(t => t.QrToken))[^32..];

    private async Task<PosTicketScanResult> SaveScanAsync(PosCheckInSession session, int employeeId, Ticket? ticket,
        string input, (string Status, string Detail) result, CancellationToken ct, List<Ticket>? batch = null)
    {
        var log = new TicketScanLog
        {
            GateShowtimeId = session.ShowtimeId,
            EmployeeUserId = employeeId,
            TicketId = ticket?.TicketId,
            ScanInput = batch is null ? ticket?.TicketCode ?? input : GroupMarker(batch),
            ResultCode = result.Status,
            Note = result.Detail
        };
        db.TicketScanLogs.Add(log);
        await db.SaveChangesAsync(ct);
        return ToResult(log, session, ticket, batch);
    }

    private static PosTicketScanResult ToResult(TicketScanLog log, PosCheckInSession session, Ticket? ticket, List<Ticket>? batch = null) =>
        new(log.ResultCode, log.Note ?? string.Empty, batch is null ? ticket?.SeatCodeAtSale :
            string.Join(", ", batch.Select(t => t.SeatCodeAtSale)),
            log.ResultCode == Valid ? log.TicketScanLogId : null, session);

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
            var cutoff = start.AddMinutes(settings.GateClosesAfterStartMinutes);
            return new(ShowtimeId, AuditoriumId, AuditoriumName, MovieTitle, AgeRating,
                start, end, SoldCount, AdmittedCount, start.AddMinutes(-settings.GateOpensBeforeMinutes),
                cutoff < end ? cutoff : end);
        }
    }
}
