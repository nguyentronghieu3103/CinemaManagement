using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

internal static class TicketScanStatusText
{
    internal static string Get(string status) => status switch
    {
        PosTicketScanStatus.Valid => "Vé hợp lệ",
        PosTicketScanStatus.Admitted => "Đã xác nhận qua cổng",
        PosTicketScanStatus.Undone => "Đã hoàn tác",
        PosTicketScanStatus.NotFound => "Không tìm thấy vé",
        PosTicketScanStatus.WrongShowtime => "Vé sai suất chiếu",
        PosTicketScanStatus.AlreadyUsed => "Vé đã sử dụng",
        PosTicketScanStatus.Cancelled => "Vé đã bị hủy",
        PosTicketScanStatus.RefundHeld => "Vé đang chờ hoàn tiền",
        PosTicketScanStatus.NotInWindow => "Ngoài giờ soát vé",
        _ => status
    };
}
