using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed record CustomerCinemaSettingsDto(
    string CinemaName,
    string Address,
    string Hotline,
    string OpensAt,
    string ClosesAt,
    int SeatHoldMinutes,
    int SalesCutoffMinutes,
    int RefundCutoffMinutes,
    decimal FixedRefundFee,
    int GateOpensBeforeMinutes,
    int? GateClosesAfterStartMinutes);

public sealed class CustomerSettingsService(CinemaDbContext db)
{
    public async Task<CustomerCinemaSettingsDto> GetEffectiveSettingsAsync(CancellationToken ct = default)
    {
        var row = await db.CinemaSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? CinemaSetting.CreateDefault();

        string name = string.IsNullOrWhiteSpace(row.CinemaName)
            ? CinemaSetting.DefaultCinemaName
            : row.CinemaName.Trim();

        string address = string.IsNullOrWhiteSpace(row.Address) || row.Address.Contains("Chưa cấu hình", StringComparison.OrdinalIgnoreCase)
            ? "123 Điện Biên Phủ, P.15, Q. Bình Thạnh, TP.HCM"
            : row.Address.Trim();

        string hotline = string.IsNullOrWhiteSpace(row.Hotline)
            ? "1900 8888"
            : row.Hotline.Trim();

        int holdMin = Math.Clamp((int)row.SeatHoldMinutes, 1, 120);
        int salesCutoff = Math.Clamp((int)row.SalesCutoffMinutes, 0, 600);
        int refundCutoff = Math.Clamp((int)row.RefundCutoffMinutes, 0, 10_080);
        decimal refundFee = Math.Max(0m, row.FixedRefundFee);

        return new CustomerCinemaSettingsDto(
            CinemaName: name,
            Address: address,
            Hotline: hotline,
            OpensAt: row.OpensAtLocal.ToString("HH:mm"),
            ClosesAt: row.ClosesAtLocal.ToString("HH:mm"),
            SeatHoldMinutes: holdMin,
            SalesCutoffMinutes: salesCutoff,
            RefundCutoffMinutes: refundCutoff,
            FixedRefundFee: refundFee,
            GateOpensBeforeMinutes: Math.Clamp((int)row.GateOpensBeforeMinutes, 0, 600),
            GateClosesAfterStartMinutes: row.CloseGateEarly ? Math.Clamp((int)row.GateClosesAfterStartMinutes, 0, 600) : null);
    }
}
