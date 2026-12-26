using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Một phần quà khách đổi được bằng điểm trên web. UnavailableReason khác null thì chưa đổi được.</summary>
public sealed record CustomerRewardDto(string Code, string Title, string Description, long Cost, string? UnavailableReason);

/// <summary>Ưu đãi khách đang có và chưa dùng. Code là null với quyền vé Quản lý đổi giúp, vì quyền đó không dùng mã.</summary>
public sealed record CustomerOfferDto(string Title, string? Code, string Usage, string Expiry, bool IsHeld);

/// <summary>Quà đổi điểm trên web. Giá điểm theo mức của quầy: vé theo Loyalty:RewardTicketPoints, phần còn lại 1 điểm = 100đ.</summary>
internal static class CustomerRewards
{
    internal const string FreeTicket = "FREE_2D_TICKET";
    internal const string Combo = "COMBO_COUPLE";
    internal const string Voucher = "VOUCHER_40K";
    internal const decimal VoucherAmount = 40_000m;

    /// <summary>Món mà mã đổi combo dùng được.</summary>
    internal static IQueryable<Product> ComboProducts(this IQueryable<Product> products) =>
        products.Where(p => p.CategoryCode == "Combo" && (p.ProductCode == "DEMO-FNB-COMBO" || p.ProductName == "Combo đôi"));

    internal static async Task<CustomerRewardDto[]> CatalogAsync(CinemaDbContext db, LoyaltyRewardOptions options, CancellationToken ct)
    {
        var combo = await db.Products.AsNoTracking().ComboProducts()
            .OrderByDescending(p => p.IsActive && p.IsAvailableOnline).ThenBy(p => p.ProductId)
            .Select(p => new { p.ProductName, Price = p.SalePrice ?? p.ListPrice, OnSale = p.IsActive && p.IsAvailableOnline })
            .FirstOrDefaultAsync(ct);
        return
        [
            new(FreeTicket, "Vé 2D miễn phí", "Miễn phí một ghế của suất 2D, tính cho ghế có giá cao nhất trong đơn.",
                options.RewardTicketPoints, options.RewardTicketPoints > 0 ? null : "Tạm ngừng đổi"),
            new(Combo, combo?.ProductName ?? "Combo đôi", $"Miễn phí một {combo?.ProductName ?? "Combo đôi"} khi mua kèm vé.",
                combo is null ? 0 : Points(combo.Price), combo is { OnSale: true, Price: > 0 } ? null : "Món đang tạm ngừng bán"),
            new(Voucher, "Voucher 40.000đ", "Giảm 40.000đ tiền vé. Không trừ vào tiền bắp nước.", Points(VoucherAmount), null)
        ];
    }

    /// <summary>Mã đã đổi trên web và quyền vé Quản lý đổi giúp mà khách chưa dùng.</summary>
    internal static async Task<CustomerOfferDto[]> OffersAsync(CinemaDbContext db, int memberId, CustomerRewardDto[] catalog, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var heldCodes = await LoyaltyReservations.WebBookings(db, memberId, null, now)
            .Where(p => p.BookingVoucherCode != null).Select(p => p.BookingVoucherCode).ToListAsync(ct);
        var heldRewards = await LoyaltyReservations.ReservedRewards(db, memberId, null, now).ToListAsync(ct);
        var rewards = await db.MemberRewards.AsNoTracking()
            .Where(r => r.MemberId == memberId && r.Status == "Available" && (r.ExpiresAtUtc == null || r.ExpiresAtUtc > now))
            .OrderBy(r => r.ExpiresAtUtc == null).ThenBy(r => r.ExpiresAtUtc).ThenBy(r => r.MemberRewardId)
            .Select(r => new { r.MemberRewardId, r.ExpiresAtUtc }).ToListAsync(ct);
        var vouchers = await db.CustomerVouchers.AsNoTracking().Where(v => v.MemberId == memberId && v.UsedByOrderId == null)
            .OrderBy(v => v.RewardCode).ThenBy(v => v.Code).ToListAsync(ct);

        return rewards.Select(r => new CustomerOfferDto("Vé 2D miễn phí (Quản lý đổi giúp)", null,
                "Dùng khi đặt vé trên web (đánh dấu ô quyền vé 2D miễn phí ở bước Thanh toán) hoặc khi mua vé tại quầy.",
                r.ExpiresAtUtc is { } expires
                    ? $"Hạn dùng {new DateTimeOffset(expires, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy}" : "Không hết hạn",
                heldRewards.Contains(r.MemberRewardId)))
            .Concat(vouchers.Select(v =>
            {
                var reward = catalog.FirstOrDefault(item => item.Code == v.RewardCode);
                string usage = v.RewardCode switch
                {
                    FreeTicket => "Miễn phí một ghế của suất 2D.",
                    Combo when reward?.UnavailableReason is not null => $"{reward.Title} đang tạm ngừng bán trên web. Mã vẫn giữ nguyên, dùng được khi rạp bán lại.",
                    Combo => $"Chọn {reward?.Title} ở bước Bắp nước rồi nhập mã.",
                    _ => "Giảm 40.000đ tiền vé."
                };
                return new CustomerOfferDto(reward?.Title ?? "Mã đổi điểm", v.Code, usage + " Chỉ dùng khi đặt vé trên web.",
                    "Không hết hạn", heldCodes.Contains(v.Code));
            })).ToArray();
    }

    private static long Points(decimal amount) => (long)Math.Ceiling(amount / PosMemberPolicy.DiscountPerPoint);
}
