using Cinema.DAL.Data;
using Cinema.DAL.Entities;

namespace Cinema.DAL.Repositories;

public static class RefundQueries
{
    /// <summary>Yêu cầu còn chờ duyệt, kể cả khi suất đã bắt đầu. Vé kèm bắp nước mua thêm tính là một.</summary>
    public static IQueryable<RefundRequest> AwaitingReview(this IQueryable<RefundRequest> refunds, CinemaDbContext db) =>
        refunds.Where(request => request.Status == "Pending" && !request.Order.PaymentNeedsReview).WithoutJoinedAddOns(db);

    /// <summary>Bỏ khoản bắp nước mua thêm đang đi cùng khoản hoàn vé của nó, vì hai khoản được duyệt một lần.</summary>
    public static IQueryable<RefundRequest> WithoutJoinedAddOns(this IQueryable<RefundRequest> refunds, CinemaDbContext db) =>
        refunds.Where(request => request.IsDisruption || !db.WebVnpayPayments.Any(payment =>
            payment.AddOnOrderId == request.OrderId && payment.State == "Paid" &&
            db.RefundRequests.Any(ticket => ticket.OrderId == payment.OrderId && ticket.Status == request.Status &&
                !ticket.IsDisruption && !ticket.IsRecordedInstallment)));
}
