using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Thông tin rạp, giờ hoạt động và chính sách bán vé, hoàn vé, soát vé.</summary>
public sealed class CinemaSettingsService(CinemaDbContext db)
{
    /// <summary>Chỉ đọc: chưa có cấu hình thì trả về bộ mặc định, không ghi vào dữ liệu.</summary>
    public async Task<ManagerCinemaSettings> GetAsync(CancellationToken ct) =>
        ToSettings(await db.CinemaSettings.AsNoTracking().OrderBy(x => x.CinemaSettingsId).FirstOrDefaultAsync(ct)
            ?? CinemaSetting.CreateDefault());

    public async Task<ManagerCinemaSettings> UpdateAsync(int actor, ManagerCinemaSettings input, CancellationToken ct)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.CinemaName) || string.IsNullOrWhiteSpace(input.Address))
            throw BusinessRuleException.Invalid("invalid_settings", "Tên rạp và địa chỉ không được để trống.");
        if (input.OpensAtLocal == input.ClosesAtLocal)
            throw BusinessRuleException.Invalid("invalid_hours", "Giờ mở cửa và đóng cửa phải khác nhau.");
        if (input.SeatHoldMinutes is < 1 or > 120 || input.SalesCutoffMinutes is < 0 or > 600 ||
            input.RefundCutoffMinutes is < 0 or > 10080 || input.FixedRefundFee is < 0 or > 10_000_000m ||
            input.GateOpensBeforeMinutes is < 0 or > 600 || input.GateClosesAfterStartMinutes is < 0 or > 600)
            throw BusinessRuleException.Invalid("invalid_policy", "Thông số chính sách rạp nằm ngoài giới hạn hợp lệ.");
        if (input.CloseGateEarly && GateWindow.Problem(input.GateOpensBeforeMinutes, input.GateClosesAfterStartMinutes) is { } problem)
            throw BusinessRuleException.Invalid("gate_window_too_short", problem);

        var settings = await db.CinemaSettings.OrderBy(x => x.CinemaSettingsId).FirstOrDefaultAsync(ct);
        if (settings is null)
            db.CinemaSettings.Add(settings = CinemaSetting.CreateDefault());
        if (!HotlineRules.IsValid(input.Hotline, settings.Hotline))
            throw BusinessRuleException.Invalid("invalid_hotline", HotlineRules.ErrorMessage);
        var before = Snapshot(settings);
        settings.CinemaName = input.CinemaName.Trim();
        settings.Address = input.Address.Trim();
        settings.Hotline = string.IsNullOrWhiteSpace(input.Hotline) ? null : input.Hotline.Trim();
        settings.OpensAtLocal = input.OpensAtLocal;
        settings.ClosesAtLocal = input.ClosesAtLocal;
        settings.SeatHoldMinutes = input.SeatHoldMinutes;
        settings.SalesCutoffMinutes = input.SalesCutoffMinutes;
        settings.RefundCutoffMinutes = input.RefundCutoffMinutes;
        settings.FixedRefundFee = input.FixedRefundFee;
        settings.GateOpensBeforeMinutes = input.GateOpensBeforeMinutes;
        settings.GateClosesAfterStartMinutes = input.GateClosesAfterStartMinutes;
        settings.CloseGateEarly = input.CloseGateEarly;
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = DateTime.UtcNow, ActionCode = "SettingsUpdated", EntityType = "CinemaSettings",
            EntityKey = settings.CinemaSettingsId.ToString(),
            DetailsJson = AuditDetails.Json(new { changes = AuditDetails.Diff(before, Snapshot(settings)) })
        });
        await db.SaveChangesAsync(ct);
        return ToSettings(settings);
    }

    private static (string, object?)[] Snapshot(CinemaSetting settings) =>
    [
        ("Tên rạp", settings.CinemaName), ("Địa chỉ", settings.Address), ("Hotline", settings.Hotline),
        ("Giờ mở cửa", settings.OpensAtLocal), ("Giờ đóng cửa", settings.ClosesAtLocal),
        ("Giữ ghế (phút)", settings.SeatHoldMinutes), ("Ngừng bán trước giờ chiếu (phút)", settings.SalesCutoffMinutes),
        ("Hạn hoàn vé (phút)", settings.RefundCutoffMinutes), ("Phí hoàn vé (đ)", settings.FixedRefundFee),
        ("Mở soát vé sớm (phút)", settings.GateOpensBeforeMinutes), ("Đóng cổng sớm", settings.CloseGateEarly),
        ("Đóng cổng sau giờ bắt đầu (phút)", settings.GateClosesAfterStartMinutes)
    ];

    private static ManagerCinemaSettings ToSettings(CinemaSetting x) =>
        new(x.CinemaName, x.Address, x.Hotline, x.OpensAtLocal, x.ClosesAtLocal, x.SeatHoldMinutes, x.SalesCutoffMinutes,
            x.RefundCutoffMinutes, x.FixedRefundFee, x.GateOpensBeforeMinutes, x.GateClosesAfterStartMinutes, x.CloseGateEarly);
}
