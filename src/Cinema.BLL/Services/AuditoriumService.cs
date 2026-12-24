using System.Data;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class AuditoriumService(AuditoriumRepository rooms, CinemaDbContext db)
{
    public Task<List<ManagerAuditoriumRow>> ListAsync(CancellationToken ct) => rooms.ListAsync(ct);

    public async Task<ManagerSeatMap> SeatMapAsync(int id, CancellationToken ct) =>
        await rooms.SeatMapAsync(id, ct)
        ?? throw BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");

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
                CheckedIn = db.Tickets.Any(other => other.OrderId == order.OrderId && other.CheckedInAtUtc != null),
                Queued = db.RefundRequests.Any(refund => refund.OrderId == order.OrderId && refund.IsDisruption &&
                    (refund.Status == "Pending" || refund.Status == "Approved"))
            }).ToListAsync(ct);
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
                first.PaymentNeedsReview ? "Chờ Admin đối soát thanh toán" :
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
}
