using System.Data;
using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Phòng chiếu và sơ đồ ghế: tạo, sửa, xóa phòng; đổi loại ghế, khóa ghế và hoàn tiền vé ở ghế bị khóa.</summary>
public sealed class AuditoriumService(AuditoriumRepository rooms, CinemaDbContext db)
{
    private static readonly Regex RoomCodePattern = new("^[A-Z0-9_-]{1,24}$", RegexOptions.Compiled);

    public Task<List<ManagerAuditoriumRow>> ListAsync(CancellationToken ct) => rooms.ListAsync(ct);

    public async Task<ManagerSeatMap> SeatMapAsync(int id, CancellationToken ct) =>
        await rooms.SeatMapAsync(id, ct)
        ?? throw RoomNotFound();

    public async Task<ManagerAuditoriumRow> CreateAsync(int actor, ManagerAuditoriumInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_room", "Thiếu thông tin phòng chiếu.");
        string code = string.IsNullOrWhiteSpace(input.Code) ? await NextCodeAsync(ct) : input.Code.Trim().ToUpperInvariant();
        string name = (input.Name ?? "").Trim();
        if (!RoomCodePattern.IsMatch(code))
            throw BusinessRuleException.Invalid("invalid_room_code", "Mã phòng chỉ gồm chữ in hoa, số, '-' hoặc '_' (tối đa 24 ký tự).");
        if (name.Length is 0 or > 100)
            throw BusinessRuleException.Invalid("invalid_room_name", "Tên phòng không được trống và tối đa 100 ký tự.");
        if (input.Rows is < 1 or > 26 || input.Columns is < 1 or > 40)
            throw BusinessRuleException.Invalid("invalid_room_size", "Phòng có 1–26 hàng (A–Z) và 1–40 cột.");
        if (input.SweetboxRows < 0 || input.SweetboxRows >= input.Rows)
            throw BusinessRuleException.Invalid("invalid_sweetbox_rows", "Số hàng ghế đôi phải nhỏ hơn tổng số hàng.");
        if (input.SweetboxRows > 0 && input.Columns < 2)
            throw BusinessRuleException.Invalid("invalid_sweetbox_rows", "Ghế đôi cần ít nhất 2 cột.");
        bool hasVip = input.VipFromRow != 0; // 0 = phòng không có hàng VIP
        int firstSweetboxRow = input.Rows - input.SweetboxRows + 1;
        if (hasVip && (input.VipFromRow < 1 || input.VipToRow < input.VipFromRow || input.VipToRow >= firstSweetboxRow))
            throw BusinessRuleException.Invalid("invalid_vip_rows", "Hàng VIP phải nằm trước các hàng ghế đôi, và \"đến hàng\" không được nhỏ hơn \"từ hàng\".");
        if (await db.Auditoriums.AnyAsync(a => a.AuditoriumCode == code, ct))
            throw new BusinessRuleException("room_code_exists", $"Mã phòng {code} đã tồn tại.");

        var room = new Auditorium
        {
            AuditoriumCode = code,
            AuditoriumName = name,
            Supports3D = input.Supports3D,
            RowCount = input.Rows,
            ColumnCount = input.Columns,
            IsActive = true
        };
        for (short row = 1; row <= input.Rows; row++)
        {
            string seatType = row >= firstSweetboxRow ? "Sweetbox"
                : hasVip && row >= input.VipFromRow && row <= input.VipToRow ? "VIP"
                : "Standard";
            // Ghế đôi chiếm 2 cột: đặt ở cột lẻ, bỏ cột cuối nếu không đủ chỗ.
            for (short column = 1; column <= input.Columns; column += (short)(seatType == "Sweetbox" ? 2 : 1))
            {
                if (seatType == "Sweetbox" && column + 1 > input.Columns)
                    break;
                room.Seats.Add(new Seat
                {
                    SeatCode = $"{(char)('A' + row - 1)}{column:00}",
                    RowNumber = row,
                    ColumnNumber = column,
                    SeatType = seatType,
                    IsActive = true
                });
            }
        }

        db.Auditoriums.Add(room);
        await db.SaveChangesAsync(ct);
        Audit(actor, "AuditoriumCreated", code,
            new { name, input.Rows, input.Columns, Seats = room.Seats.Count });
        await db.SaveChangesAsync(ct);
        return await rooms.RoomRowAsync(room.AuditoriumId, ct);
    }

    public async Task<ManagerAuditoriumRow> UpdateAsync(int actor, int id, ManagerAuditoriumUpdateInput input, CancellationToken ct)
    {
        string name = (input?.Name ?? "").Trim();
        if (name.Length is 0 or > 100)
            throw BusinessRuleException.Invalid("invalid_room_name", "Tên phòng không được trống và tối đa 100 ký tự.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Cùng khóa với lúc tạo suất, để hai người bấm cùng lúc không lọt suất vào phòng vừa chuyển bảo trì.
        await LockLayoutAsync(db, id, ct);
        var room = await db.Auditoriums.SingleOrDefaultAsync(a => a.AuditoriumId == id, ct) ?? throw RoomNotFound();
        DateTime now = DateTime.UtcNow;
        var showtimes = db.Showtimes.Where(s => s.AuditoriumId == id && s.SalesStatus != "Cancelled");

        if (room.Supports3D && !input!.Supports3D)
            await ShowtimesBlockingException.ThrowIfAnyAsync(db, showtimes.Where(s => s.FormatCode == "3D" && s.StartsAtUtc > now), "room_has_3d_showtimes",
                count => $"Phòng còn {count} suất 3D sắp chiếu nên chưa thể bỏ hỗ trợ 3D.", ct);
        if (room.IsActive && !input!.IsActive)
            await ShowtimesBlockingException.ThrowIfAnyAsync(db, showtimes.Where(s => s.EndsAtUtc > now), "room_has_showtimes",
                count => $"Phòng còn {count} suất đang chiếu hoặc sắp chiếu nên chưa chuyển sang bảo trì được.", ct);

        var before = Snapshot(room);
        await ResizeAsync(room, input!.Rows ?? room.RowCount, input.Columns ?? room.ColumnCount, ct);
        room.AuditoriumName = name;
        room.Supports3D = input.Supports3D;
        room.IsActive = input.IsActive;
        Audit(actor, "AuditoriumUpdated", room.AuditoriumCode, new { name, changes = AuditDetails.Diff(before, Snapshot(room)) });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await rooms.RoomRowAsync(id, ct);
    }

    private static (string, object?)[] Snapshot(Auditorium room) =>
    [
        ("Tên phòng", room.AuditoriumName), ("Hỗ trợ 3D", room.Supports3D),
        ("Trạng thái", room.IsActive ? "Hoạt động" : "Bảo trì"), ("Số hàng", room.RowCount), ("Số cột", room.ColumnCount)
    ];

    /// <summary>
    /// Đổi số hàng, số cột của phòng chưa từng có suất chiếu. Loại ghế và ghế khóa đã chỉnh được giữ lại,
    /// các hàng ghế đôi ở cuối phòng vẫn nằm cuối, hàng thêm mới là ghế thường.
    /// </summary>
    private async Task ResizeAsync(Auditorium room, short rows, short columns, CancellationToken ct)
    {
        if (rows == room.RowCount && columns == room.ColumnCount)
            return;
        if (rows is < 1 or > 26 || columns is < 1 or > 40)
            throw BusinessRuleException.Invalid("invalid_room_size", "Phòng có 1–26 hàng (A–Z) và 1–40 cột.");
        if (await db.Showtimes.AnyAsync(s => s.AuditoriumId == room.AuditoriumId, ct))
            throw new BusinessRuleException("room_in_use", "Phòng đã có suất chiếu nên không đổi được số hàng và số cột.");

        var layout = await rooms.SeatMapAsync(room.AuditoriumId, ct) ?? throw RoomNotFound();
        var old = layout.Seats.ToLookup(seat => seat.Row);
        int coupleRows = 0;
        while (coupleRows < room.RowCount && old[room.RowCount - coupleRows] is var last && last.Any() &&
               last.All(seat => seat.SeatType == "Sweetbox"))
            coupleRows++;
        if (coupleRows > 0 && (coupleRows >= rows || columns < 2))
            throw BusinessRuleException.Invalid("invalid_room_size",
                $"Phòng đang có {coupleRows} hàng ghế đôi ở cuối nên cần ít nhất {coupleRows + 1} hàng và 2 cột.");

        var seats = new List<Seat>();
        for (int row = 1; row <= rows; row++)
        {
            int source = row > rows - coupleRows ? row - rows + room.RowCount
                : row <= room.RowCount - coupleRows ? row : 0;
            var kept = old[source].Where(seat => seat.Column + seat.ColumnSpan - 1 <= columns).ToList();
            string type = kept.MaxBy(seat => seat.Column)?.SeatType ?? (row > rows - coupleRows ? "Sweetbox" : "Standard");
            int span = type == "Sweetbox" ? 2 : 1;
            foreach (var seat in kept)
                Add(row, seat.Column, seat.SeatType, seat.IsActive);
            for (int column = kept.Select(seat => seat.Column + seat.ColumnSpan).DefaultIfEmpty(1).Max();
                 column + span - 1 <= columns; column += span)
                Add(row, column, type, true);
        }

        await db.Seats.Where(s => s.AuditoriumId == room.AuditoriumId).ExecuteDeleteAsync(ct);
        db.Seats.AddRange(seats);
        room.RowCount = rows;
        room.ColumnCount = columns;

        void Add(int row, int column, string type, bool active) => seats.Add(new Seat
        {
            AuditoriumId = room.AuditoriumId, SeatCode = $"{(char)('A' + row - 1)}{column:00}", RowNumber = (short)row,
            ColumnNumber = (short)column, SeatType = type, IsActive = active
        });
    }

    /// <summary>Chỉ xóa được phòng chưa từng có suất chiếu (kèm toàn bộ ghế); phòng đã dùng thì chuyển sang bảo trì.</summary>
    public async Task DeleteAsync(int actor, int id, CancellationToken ct)
    {
        var room = await db.Auditoriums.SingleOrDefaultAsync(a => a.AuditoriumId == id, ct) ?? throw RoomNotFound();
        int showtimes = await db.Showtimes.CountAsync(s => s.AuditoriumId == id, ct);
        if (showtimes > 0)
            throw new BusinessRuleException("room_in_use",
                $"Phòng đã có {showtimes} suất chiếu (kể cả suất đã qua) nên không xóa được để giữ lịch sử vé. Hãy chuyển phòng sang Bảo trì.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Seats.Where(s => s.AuditoriumId == id).ExecuteDeleteAsync(ct);
        db.Auditoriums.Remove(room);
        Audit(actor, "AuditoriumDeleted", room.AuditoriumCode, new { room.AuditoriumName });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    /// <summary>Mã phòng kế tiếp theo dạng P01, P02… (bỏ qua mã đặt tay không theo dạng này).</summary>
    public async Task<string> NextCodeAsync(CancellationToken ct)
    {
        var codes = await db.Auditoriums.AsNoTracking().Select(a => a.AuditoriumCode).ToListAsync(ct);
        int next = codes.Select(code => code.Length > 1 && code[0] == 'P' && int.TryParse(code.Substring(1), out int number) ? number : 0)
            .DefaultIfEmpty(0).Max() + 1;
        return $"P{next:00}";
    }

    /// <summary>Xem trước các hóa đơn có vé ở ghế sắp bị khóa; không ghi dữ liệu.</summary>
    public async Task<List<ManagerSeatLockImpact>> LockImpactAsync(int id, ManagerSeatMapInput input, CancellationToken ct)
    {
        var map = await SeatMapAsync(id, ct);
        return await FindLockImpactAsync(NewlyLocked(map, ApplyEdits(input, map)), DateTime.UtcNow, ct);
    }

    public async Task<ManagerSeatMap> SaveSeatMapAsync(int id, int actor, ManagerSeatMapInput input, CancellationToken ct)
    {
        // Khóa hoàn tiền của các hóa đơn được xác nhận phải lấy trước mọi khóa khác, giống luồng hủy suất và chi tiền.
        var confirmed = (input?.RefundOrderIds ?? []).Distinct().ToArray();
        var lockedOrders = await WithAddOnsAsync(confirmed, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        foreach (int orderId in lockedOrders)
            await PosOrderService.LockRefundAsync(db, orderId, ct);
        await LockLayoutAsync(db, id, ct);
        var map = await SeatMapAsync(id, ct);
        var layout = ApplyEdits(input!, map);

        var before = map.Seats.ToDictionary(seat => (seat.Row, seat.Column));
        var after = layout.Seats.ToDictionary(seat => (seat.Row, seat.Column));
        var changed = before.Keys.Union(after.Keys).Where(position =>
        {
            before.TryGetValue(position, out var previous);
            after.TryGetValue(position, out var next);
            return previous?.SeatType != next?.SeatType || previous?.IsActive != next?.IsActive;
        }).ToArray();

        var physical = (await rooms.TrackedSeatsAsync(id, ct))
            .ToDictionary(seat => ((int)seat.RowNumber, (int)seat.ColumnNumber));
        var protectedIds = changed.Where(position => before.GetValueOrDefault(position)?.SeatType !=
                after.GetValueOrDefault(position)?.SeatType && physical.ContainsKey(position))
            .Select(position => physical[position].SeatId).ToArray();
        var now = DateTime.UtcNow;
        if (protectedIds.Length > 0 && await db.ShowtimeSeats.AnyAsync(seat => seat.AuditoriumId == id &&
            protectedIds.Contains(seat.SeatId) && seat.Showtime.SalesStatus != "Cancelled" &&
            seat.Showtime.RoomBusyUntilUtc > now && (seat.HoldUntilUtc > now ||
                (seat.Ticket != null && seat.Ticket.CancelledAtUtc == null)), ct))
        {
            throw new BusinessRuleException("seat_layout_in_use",
                "Có ghế đang được giữ hoặc đã bán cho suất chưa kết thúc. Không thể gộp, tách hoặc đổi loại ghế đó.");
        }

        await RefundLockedSeatsAsync(id, actor, NewlyLocked(map, layout), confirmed, lockedOrders, input!.LockReason, now, ct);

        foreach (var position in changed)
        {
            after.TryGetValue(position, out var next);
            if (!physical.TryGetValue(position, out var seat))
            {
                if (next is null)
                    continue;
                seat = new Seat
                {
                    AuditoriumId = id,
                    RowNumber = (short)next.Row,
                    ColumnNumber = (short)next.Column,
                    SeatCode = next.Code
                };
                physical.Add(position, seat);
                db.Seats.Add(seat);
            }

            // Giữ bản ghi ghế bị che để bảo toàn mã ghế và các vé cũ tham chiếu tới nó.
            seat.IsActive = next?.IsActive == true;
            if (next is not null)
                seat.SeatType = next.SeatType;
        }

        await db.SaveChangesAsync(ct);
        var changedSeats = changed.Select(position => physical[position]).ToDictionary(seat => seat.SeatId);
        await SyncUpcomingSeatsAsync(id, changedSeats, now, ct);
        await transaction.CommitAsync(ct);
        return await SeatMapAsync(id, ct);
    }

    private static ManagerSeatLayout ApplyEdits(ManagerSeatMapInput input, ManagerSeatMap map)
    {
        var layout = new ManagerSeatLayout(map);
        foreach (var edit in GetEdits(input, map))
        {
            if (layout.Apply(edit) is { } error)
                throw BusinessRuleException.Invalid("invalid_seat_layout", error);
        }
        return layout;
    }

    /// <summary>Ghế đang bán được mà sơ đồ mới sẽ khóa.</summary>
    private static ManagerSeat[] NewlyLocked(ManagerSeatMap map, ManagerSeatLayout layout)
    {
        var locked = layout.Seats.Where(seat => !seat.IsActive).Select(seat => (seat.Row, seat.Column)).ToHashSet();
        return map.Seats.Where(seat => seat.IsActive && locked.Contains((seat.Row, seat.Column))).ToArray();
    }

    /// <summary>Hóa đơn và các đơn bắp nước mua thêm của chúng, theo thứ tự tăng dần để tránh khóa chéo.</summary>
    private async Task<int[]> WithAddOnsAsync(int[] orderIds, CancellationToken ct)
    {
        if (orderIds.Length == 0)
            return [];
        var addOns = await db.WebVnpayPayments.AsNoTracking()
            .Where(payment => orderIds.Contains(payment.OrderId) && payment.State == "Paid" && payment.AddOnOrderId != null)
            .Select(payment => payment.AddOnOrderId!.Value).ToArrayAsync(ct);
        return orderIds.Union(addOns).Order().ToArray();
    }

    private async Task<List<ManagerSeatLockImpact>> FindLockImpactAsync(ManagerSeat[] seats, DateTime now, CancellationToken ct)
    {
        if (seats.Length == 0)
            return [];
        var seatIds = seats.Select(seat => seat.SeatId).ToArray();
        var held = await db.ShowtimeSeats.AsNoTracking()
            .Where(seat => seatIds.Contains(seat.SeatId) && seat.HeldByOrderId != null && seat.HoldUntilUtc > now &&
                seat.Showtime.SalesStatus != "Cancelled" && seat.Showtime.StartsAtUtc > now)
            .Select(seat => seat.SeatId).Distinct().ToArrayAsync(ct);
        if (held.Length > 0)
            throw new BusinessRuleException("seat_held",
                $"Ghế {string.Join(", ", seats.Where(seat => held.Contains(seat.SeatId)).Select(seat => seat.Code))} " +
                "đang có khách giữ để thanh toán. Chờ vài phút rồi thử lại.");

        var tickets = await (from ticket in db.Tickets.AsNoTracking()
            join showtime in db.Showtimes on ticket.ShowtimeId equals showtime.ShowtimeId
            join order in db.Orders on ticket.OrderId equals order.OrderId
            where seatIds.Contains(ticket.SeatId) && ticket.CancelledAtUtc == null && order.Status == "Paid" &&
                showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > now
            orderby showtime.StartsAtUtc, order.OrderId, ticket.SeatCodeAtSale
            select new
            {
                order.OrderId, order.OrderCode, order.PaymentNeedsReview, Amount = order.TotalAmount ?? 0,
                ticket.TicketCode, ticket.SeatCodeAtSale, showtime.Movie.Title, showtime.StartsAtUtc,
                Customer = db.Members.Where(member => member.MemberId == order.MemberId)
                    .Select(member => member.FullName + " · " + member.Phone).FirstOrDefault(),
                Entered = ticket.CheckedInAtUtc != null,
                CheckedIn = db.Tickets.Any(other => other.OrderId == order.OrderId && other.CheckedInAtUtc != null),
                Queued = db.RefundRequests.Any(refund => refund.OrderId == order.OrderId && refund.IsDisruption &&
                    (refund.Status == "Pending" || refund.Status == "Approved"))
            }).ToListAsync(ct);
        // Hoàn tiền tính theo cả hóa đơn, nên người đi cùng đã vào thì người chưa vào sẽ mất ghế mà không được hoàn.
        var waiting = tickets.Where(ticket => ticket is { CheckedIn: true, Entered: false, Queued: false }).ToArray();
        if (waiting.Length > 0)
            throw new BusinessRuleException("seat_guest_waiting",
                $"Chưa khóa được ghế {string.Join(", ", waiting.Select(ticket => ticket.SeatCodeAtSale).Distinct())}: khách chưa vào, " +
                "nhưng người đi cùng hóa đơn đã qua cổng nên không hoàn tiền tự động được. " +
                "Nhờ Nhân viên hoàn tác lượt soát vé của hóa đơn này rồi khóa lại để hoàn 100%, hoặc chờ suất bắt đầu rồi khóa.");
        var orderIds = tickets.Select(ticket => ticket.OrderId).Distinct().ToArray();
        var addOns = (await (from payment in db.WebVnpayPayments.AsNoTracking()
            join order in db.Orders on payment.AddOnOrderId equals (int?)order.OrderId
            where orderIds.Contains(payment.OrderId) && payment.State == "Paid" && order.Status == "Paid"
            select new { payment.OrderId, Amount = order.TotalAmount ?? 0 }).ToListAsync(ct))
            .ToLookup(addOn => addOn.OrderId, addOn => addOn.Amount);

        return tickets.GroupBy(ticket => ticket.OrderId).Select(group =>
        {
            var first = group.First();
            return new ManagerSeatLockImpact(first.OrderId, first.OrderCode,
                string.Join(", ", group.Select(ticket => ticket.TicketCode)),
                string.Join(", ", group.Select(ticket => ticket.SeatCodeAtSale)), first.Title,
                new DateTimeOffset(first.StartsAtUtc, TimeSpan.Zero).ToOffset(Cinema.Shared.CinemaLocalTime.Offset),
                first.Customer, first.Amount + addOns[first.OrderId].Sum(),
                first.CheckedIn ? "Khách đã qua cổng" :
                first.PaymentNeedsReview ? "Chờ Quản lý đối soát thanh toán" :
                first.Queued ? "Đã có khoản hoàn" : null);
        }).ToList();
    }

    /// <summary>Chỉ khóa ghế đã bán khi Quản lý đã xem và xác nhận đúng các hóa đơn phải hoàn.</summary>
    private async Task RefundLockedSeatsAsync(int auditoriumId, int actor, ManagerSeat[] seats, int[] confirmed,
        int[] lockedOrders, string? rawReason, DateTime now, CancellationToken ct)
    {
        var impact = (await FindLockImpactAsync(seats, now, ct)).Where(order => order.SkipReason is null).ToArray();
        if (impact.Length == 0)
            return;
        var ids = impact.Select(order => order.OrderId).ToArray();
        var affected = await WithAddOnsAsync(ids, ct);
        if (ids.Except(confirmed).Any() || affected.Except(lockedOrders).Any())
            throw new BusinessRuleException("seat_orders_changed",
                "Ghế sắp khóa đã có người mua. Bấm Lưu lại để xem các vé bị ảnh hưởng và xác nhận hoàn tiền.");
        string reason = rawReason?.Trim() ?? string.Empty;
        if (reason.Length is < 1 or > 200)
            throw BusinessRuleException.Invalid("lock_reason", "Nhập lý do khóa ghế (tối đa 200 ký tự).");

        var seatText = impact.ToDictionary(order => order.OrderId, order => order.Seats);
        var parents = (await db.WebVnpayPayments.AsNoTracking()
                .Where(payment => ids.Contains(payment.OrderId) && payment.State == "Paid" && payment.AddOnOrderId != null)
                .Select(payment => new { payment.OrderId, AddOn = payment.AddOnOrderId!.Value }).ToListAsync(ct))
            .ToDictionary(link => link.AddOn, link => link.OrderId);
        var paid = await db.Orders.AsNoTracking()
            .Where(order => affected.Contains(order.OrderId) && order.Status == "Paid" && !order.PaymentNeedsReview)
            .Select(order => new { order.OrderId, Amount = order.TotalAmount ?? 0 }).ToListAsync(ct);
        await RefundPolicy.DisruptOrdersAsync(db, paid.Select(order =>
        {
            string text = $"Ghế {seatText[parents.GetValueOrDefault(order.OrderId, order.OrderId)]} bị khóa: {reason}";
            return (order.OrderId, order.Amount, text.Length > 400 ? text[..400] : text);
        }).ToArray(), actor, now, ct);
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = now, ActionCode = "SoldSeatsLocked", EntityType = "Auditorium",
            EntityKey = auditoriumId.ToString(), DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                reason, seats = seats.Select(seat => seat.Code), orderIds = paid.Select(order => order.OrderId)
            })
        });
    }

    internal static Task LockLayoutAsync(CinemaDbContext db, int auditoriumId, CancellationToken ct) =>
        PosSeatHoldService.LockResourceAsync(db, $"Cinema.Auditorium.SeatLayout:{auditoriumId}", ct);

    private static IReadOnlyList<ManagerSeatEdit> GetEdits(ManagerSeatMapInput input, ManagerSeatMap map)
    {
        if (input?.Edits is { Count: > 0 } edits && edits.All(edit => edit is not null))
        {
            if (input.OriginalSeats is null || !map.Seats.SequenceEqual(input.OriginalSeats))
                throw new BusinessRuleException("seat_layout_changed", "Sơ đồ ghế vừa thay đổi. Hãy mở lại sơ đồ rồi thử lại.");
            return edits;
        }

        if (input?.Seats is not { Count: > 0 } changes || changes.Any(change => change is null) ||
            changes.Select(change => change.SeatId).Distinct().Count() != changes.Count)
            throw BusinessRuleException.Invalid("invalid_seats", "Danh sách thay đổi ghế trống hoặc không hợp lệ.");

        var byId = map.Seats.ToDictionary(seat => seat.SeatId);
        return changes.Select(change =>
        {
            if (!byId.TryGetValue(change.SeatId, out var seat))
                throw BusinessRuleException.Invalid("seat_not_in_room", "Có ghế không thuộc sơ đồ phòng này.");
            return new ManagerSeatEdit(seat.Row, seat.Column, change.SeatType, change.IsActive);
        }).ToArray();
    }

    private async Task SyncUpcomingSeatsAsync(int auditoriumId, Dictionary<int, Seat> seats, DateTime now,
        CancellationToken ct)
    {
        if (seats.Count == 0)
            return;

        var showtimeIds = await db.Showtimes.Where(showtime => showtime.AuditoriumId == auditoriumId &&
                showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > now)
            .Select(showtime => showtime.ShowtimeId).ToArrayAsync(ct);
        var seatIds = seats.Keys.ToArray();
        var existing = (await db.ShowtimeSeats.Where(seat => showtimeIds.Contains(seat.ShowtimeId) &&
                seatIds.Contains(seat.SeatId)).ToListAsync(ct))
            .ToDictionary(seat => (seat.ShowtimeId, seat.SeatId));

        foreach (int showtimeId in showtimeIds)
        {
            foreach (var seat in seats.Values)
            {
                if (existing.TryGetValue((showtimeId, seat.SeatId), out var showtimeSeat))
                {
                    showtimeSeat.SeatType = seat.SeatType;
                    showtimeSeat.IsOpenForSale = seat.IsActive;
                }
                else if (seat.IsActive)
                    db.ShowtimeSeats.Add(new ShowtimeSeat
                    {
                        ShowtimeId = showtimeId,
                        AuditoriumId = auditoriumId,
                        SeatId = seat.SeatId,
                        SeatType = seat.SeatType
                    });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private void Audit(int actor, string action, string key, object details) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = "Auditorium", EntityKey = key,
            DetailsJson = AuditDetails.Json(details), OccurredAtUtc = DateTime.UtcNow
        });

    private static BusinessRuleException RoomNotFound() => BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");
}
