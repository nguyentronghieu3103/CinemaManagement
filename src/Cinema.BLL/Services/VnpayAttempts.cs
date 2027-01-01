using System.Globalization;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Quy tắc dùng chung cho lượt trả VNPAY tại quầy và trên web.</summary>
internal static class VnpayAttempts
{
    /// <summary>
    /// Hủy lượt trả: hết hạn ngay, nên tiền về sau đó không phát hành vé mà chuyển sang chờ Quản lý đối soát.
    /// Trả về dòng nhật ký để ghi cùng giao dịch.
    /// </summary>
    internal static AuditLog Cancel(IVnpayAttempt attempt, string orderCode, int actorUserId, string actionCode, DateTime now)
    {
        attempt.State = "Failed";
        attempt.ExpiresAtUtc = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        return new AuditLog
        {
            ActorUserId = actorUserId, OccurredAtUtc = now, ActionCode = actionCode, EntityType = "Order",
            EntityKey = attempt.OrderId.ToString(CultureInfo.InvariantCulture),
            DetailsJson = AuditDetails.Json(new { orderCode, total = attempt.Amount })
        };
    }

    /// <summary>Trạng thái để trả lời khách, giống nhau ở quầy và trên web (xem PosVnpayLookupState).</summary>
    internal static string CustomerState(string state, DateTime expiresAtUtc, DateTime now) => state switch
    {
        "Paid" => PosVnpayLookupState.Paid,
        "Resolved" => PosVnpayLookupState.Refunded,
        "Failed" => PosVnpayLookupState.NotCharged,
        "Waiting" when expiresAtUtc > now => PosVnpayLookupState.Waiting,
        _ => PosVnpayLookupState.AwaitingReview
    };
}
