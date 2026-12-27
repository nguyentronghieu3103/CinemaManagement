using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Nơi bán. Any bỏ qua công tắc bán, dùng cho đơn web đã trả tiền và khi kiểm kho.</summary>
internal enum SaleChannel { Pos, Web, Any }

public sealed class PosConcessionService(CinemaDbContext db)
{
    /// <summary><paramref name="draftOrderId"/> là đơn nhân viên đang sửa: món đơn đó đang giữ vẫn tính là còn hàng.</summary>
    public async Task<List<PosConcessionProduct>> GetCatalogAsync(int employeeId, int? draftOrderId, CancellationToken ct)
    {
        int? ownDraft = draftOrderId is null ? null : await db.Orders.AsNoTracking()
            .Where(order => order.OrderId == draftOrderId && order.CreatedByUserId == employeeId)
            .Select(order => (int?)order.OrderId).SingleOrDefaultAsync(ct);
        return await Catalog(DateTime.UtcNow, SaleChannel.Pos, ownDraft: ownDraft).ToListAsync(ct);
    }

    internal IQueryable<PosConcessionProduct> Catalog(DateTime now, SaleChannel channel, int[]? ids = null,
        Guid? ownWebAttempt = null, int? ownDraft = null) => Catalog(db.PendingCounterSales(now), now, channel, ids, ownWebAttempt, ownDraft);

    private IQueryable<PosConcessionProduct> Catalog(IQueryable<Order> counterSales, DateTime now, SaleChannel channel,
        int[]? ids, Guid? ownWebAttempt, int? ownDraft) => OnSale(channel)
        .Where(product => ids == null || ids.Contains(product.ProductId))
        .OrderBy(product => product.CategoryCode).ThenBy(product => product.ProductName).ThenBy(product => product.ProductId)
        .Select(product => new PosConcessionProduct(product.ProductId, product.ProductName, product.CategoryCode,
            product.Description, product.ImageUrl, product.SalePrice ?? product.ListPrice,
            product.StockMovements.Sum(entry => (long)entry.QuantityDelta) - product.OrderProducts
                .Where(line => line.Order.SalesChannel == "POS" && line.Order.Status == "Draft" &&
                    (ownDraft == null || line.OrderId != ownDraft) &&
                    (db.ShowtimeSeats.Any(seat => seat.HeldByOrderId == line.OrderId && seat.HoldUntilUtc > now) ||
                        counterSales.Any(order => order.OrderId == line.OrderId)))
                .Sum(line => (long)line.Quantity) - db.WebStockReservations
                .Where(stock => stock.ProductId == product.ProductId && stock.AttemptId != ownWebAttempt &&
                    stock.Payment.State == "Waiting" && stock.Payment.ExpiresAtUtc > now &&
                    db.Orders.Any(o => o.OrderId == stock.Payment.OrderId && o.Showtime.SalesStatus != "Cancelled" &&
                        (o.Status == "PendingPayment" || (o.Status == "Paid" && stock.Payment.Purpose == "AddOn"))))
                .Sum(stock => (long)stock.Quantity)));

    private IQueryable<Product> OnSale(SaleChannel channel) => channel switch
    {
        SaleChannel.Pos => db.Products.AsNoTracking().Where(product => product.IsActive && product.IsAvailableAtPos),
        SaleChannel.Web => db.Products.AsNoTracking().Where(product => product.IsActive && product.IsAvailableOnline),
        _ => db.Products.AsNoTracking()
    };
}
