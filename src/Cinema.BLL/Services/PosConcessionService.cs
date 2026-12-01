using Cinema.DAL.Data;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class PosConcessionService(CinemaDbContext db)
{
    public Task<List<PosConcessionProduct>> GetCatalogAsync(CancellationToken ct) => Catalog(DateTime.UtcNow).ToListAsync(ct);

    internal IQueryable<PosConcessionProduct> Catalog(DateTime now, int[]? ids = null) => db.Products.AsNoTracking()
        .Where(product => product.IsActive && product.IsAvailableAtPos && (ids == null || ids.Contains(product.ProductId)))
        .OrderBy(product => product.CategoryCode).ThenBy(product => product.ProductName).ThenBy(product => product.ProductId)
        .Select(product => new PosConcessionProduct(product.ProductId, product.ProductName, product.CategoryCode,
            product.Description, product.ImageUrl, product.SalePrice ?? product.ListPrice,
            product.StockMovements.Sum(entry => (long)entry.QuantityDelta) - product.OrderProducts
                .Where(line => line.Order.SalesChannel == "POS" && line.Order.Status == "Draft" &&
                    db.ShowtimeSeats.Any(seat => seat.HeldByOrderId == line.OrderId && seat.HoldUntilUtc > now))
                .Sum(line => (long)line.Quantity)));
}
