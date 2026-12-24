using Cinema.DAL.Entities;

namespace Cinema.DAL.Repositories;

public static class RefundQueries
{
    /// <summary>Yêu cầu còn chờ duyệt. Yêu cầu của khách hết hạn khi suất bắt đầu, khoản do rạp hủy suất thì không.</summary>
    public static IQueryable<RefundRequest> AwaitingReview(this IQueryable<RefundRequest> refunds, DateTime utc) =>
        refunds.Where(request => request.Status == "Pending" && !request.Order.PaymentNeedsReview &&
            (request.IsDisruption || request.Order.Showtime.StartsAtUtc > utc));
}
