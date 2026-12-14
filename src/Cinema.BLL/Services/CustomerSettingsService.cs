using Cinema.DAL.Data;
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
    int GateClosesAfterStartMinutes);

public sealed class CustomerSettingsService(CinemaDbContext db)
{
    public async Task<CustomerCinemaSettingsDto> GetEffectiveSettingsAsync(CancellationToken ct = default)
    {
        var row = await db.CinemaSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (row is null)
        {
            return new CustomerCinemaSettingsDto(
                CinemaName: "Storyline Cinema",
                Address: "123 Điện Biên Phủ, P.15, Q. Bình Thạnh, TP.HCM",
                Hotline: "1900 8888",
                OpensAt: "08:00",
                ClosesAt: "24:00",
                SeatHoldMinutes: 10,
                SalesCutoffMinutes: 0,
                RefundCutoffMinutes: 60,
                FixedRefundFee: 10_000m,
                GateOpensBeforeMinutes: 30,
                GateClosesAfterStartMinutes: 15);
        }

        string name = string.IsNullOrWhiteSpace(row.CinemaName) || row.CinemaName.Equals("Cinema", StringComparison.OrdinalIgnoreCase)
            ? "Storyline Cinema"
            : row.CinemaName.Trim();

        string address = string.IsNullOrWhiteSpace(row.Address) || row.Address.Contains("Chưa cấu hình", StringComparison.OrdinalIgnoreCase)
            ? "123 Điện Biên Phủ, P.15, Q. Bình Thạnh, TP.HCM"
            : row.Address.Trim();

        string hotline = string.IsNullOrWhiteSpace(row.Hotline)
            ? "1900 8888"
            : row.Hotline.Trim();

        int holdMin = Math.Clamp((int)row.SeatHoldMinutes, 1, 120);
        int salesCutoff = Math.Clamp((int)row.SalesCutoffMinutes, 0, 180);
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
            GateOpensBeforeMinutes: Math.Clamp((int)row.GateOpensBeforeMinutes, 0, 240),
            GateClosesAfterStartMinutes: Math.Clamp((int)row.GateClosesAfterStartMinutes, 0, 240));
    }
}
