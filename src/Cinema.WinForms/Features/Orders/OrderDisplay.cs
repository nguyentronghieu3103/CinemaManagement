using System.Globalization;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.Orders;

internal static class OrderDisplay
{
    internal static string Money(decimal? value) =>
        value is { } amount ? $"{amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} đ" : "—";

    internal static string Payment(string? method) => method switch
    {
        "Cash" => "Tiền mặt",
        "VietQR" => "VietQR",
        "VNPAY" => "VNPAY",
        _ => "—"
    };

    internal static string Status(string order, string? refund) => refund switch
    {
        PosRefundStatus.Pending => "Chờ duyệt hoàn",
        PosRefundStatus.Approved => "Đã duyệt · chờ chi",
        PosRefundStatus.Rejected => "Đã từ chối hoàn",
        PosRefundStatus.Expired => "Hết hạn hoàn",
        PosRefundStatus.Refunded => "Đã hoàn tiền",
        _ => order == PosRefundStatus.Refunded ? "Đã hoàn tiền" : "Đã thanh toán"
    };

    internal static string Ticket(PosOrderTicket ticket) => ticket.Cancelled ? "Đã hủy" :
        ticket.CheckedIn ? "Đã qua cổng" : "Chưa qua cổng";
}
