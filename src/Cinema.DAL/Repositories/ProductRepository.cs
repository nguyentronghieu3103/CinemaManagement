using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cinema.DAL.Repositories;

public sealed record ReceiptFact(int MovementId, string? Note, DateTime CreatedAtUtc, string? Supplier,
    string Product, int Quantity, decimal? UnitCost, string CreatedBy, int ProductId);

public sealed record StockAuditFact(long Id, string Action, string Code, string? Details, DateTime OccurredAtUtc, string? Actor);

public sealed record ProductCostFact(long Stock, long ReceivedQuantity, decimal ReceivedCost);

public sealed record ProductNameFact(int Id, string Code, string Name);

public sealed class ProductRepository(CinemaDbContext db)
{
    public Task<List<ManagerProductRow>> ListAsync(CancellationToken ct) =>
        Rows(db.Products.AsNoTracking()).ToListAsync(ct);

    public Task<ManagerProductRow?> RowAsync(int id, CancellationToken ct) =>
        Rows(db.Products.AsNoTracking().Where(product => product.ProductId == id)).SingleOrDefaultAsync(ct);

    public Task<Product?> TrackedAsync(int id, CancellationToken ct) =>
        db.Products.SingleOrDefaultAsync(product => product.ProductId == id, ct);

    public Task<bool> CodeExistsAsync(string code, int? exceptId, CancellationToken ct) =>
        db.Products.AsNoTracking().AnyAsync(product => product.ProductCode == code && product.ProductId != exceptId, ct);

    public Task<List<ProductNameFact>> NamesAsync(CancellationToken ct) =>
        db.Products.AsNoTracking()
            .Select(product => new ProductNameFact(product.ProductId, product.ProductCode, product.ProductName)).ToListAsync(ct);

    public Task<List<string>> CodesWithPrefixAsync(string prefix, CancellationToken ct) =>
        db.Products.AsNoTracking().Where(product => product.ProductCode.StartsWith(prefix))
            .Select(product => product.ProductCode).ToListAsync(ct);

    public Task<List<int>> ExistingIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        db.Products.AsNoTracking().Where(product => ids.Contains(product.ProductId))
            .Select(product => product.ProductId).ToListAsync(ct);

    public Task<List<string>> SuppliersAsync(CancellationToken ct) =>
        db.StockMovements.AsNoTracking()
            .Where(entry => entry.MovementType == "Receipt" && entry.SupplierName != null)
            .Select(entry => entry.SupplierName).Distinct().OrderBy(name => name).ToListAsync(ct);

    /// <summary>Dòng nhập hàng và điều chỉnh tồn, mới nhất trước. Bỏ trống type để lấy cả hai.</summary>
    public Task<List<ReceiptFact>> HistoryAsync(string? type, DateTime? fromUtc, DateTime? toUtc, int take, CancellationToken ct) =>
        Receipts(db.StockMovements.AsNoTracking().Where(entry => (type == null || entry.MovementType == type) &&
            (fromUtc == null || entry.CreatedAtUtc >= fromUtc) && (toUtc == null || entry.CreatedAtUtc < toUtc)))
            .Take(take).ToListAsync(ct);

    /// <summary>Các lần sửa hoặc hủy dòng phiếu nhập, lấy từ nhật ký, mới nhất trước.</summary>
    public Task<List<StockAuditFact>> ReceiptChangesAsync(string entityType, string? action, DateTime? fromUtc, DateTime? toUtc,
        int take, CancellationToken ct) =>
        db.AuditLogs.AsNoTracking().Where(log => log.EntityType == entityType && (action == null || log.ActionCode == action) &&
                (fromUtc == null || log.OccurredAtUtc >= fromUtc) && (toUtc == null || log.OccurredAtUtc < toUtc))
            .OrderByDescending(log => log.OccurredAtUtc).ThenByDescending(log => log.AuditLogId).Take(take)
            .Select(log => new StockAuditFact(log.AuditLogId, log.ActionCode, log.EntityKey, log.DetailsJson,
                log.OccurredAtUtc, log.ActorUser.DisplayName)).ToListAsync(ct);

    public Task<List<ReceiptFact>> ReceiptsAsync(IReadOnlyCollection<int> movementIds, CancellationToken ct) =>
        Receipts(db.StockMovements.AsNoTracking().Where(entry => movementIds.Contains(entry.StockMovementId)))
            .ToListAsync(ct);

    /// <summary>Các dòng nhập hàng của một món, không gồm dòng điều chỉnh tồn.</summary>
    public Task<List<ReceiptFact>> ProductReceiptsAsync(int productId, int take, CancellationToken ct) =>
        Receipts(db.StockMovements.AsNoTracking()
            .Where(entry => entry.ProductId == productId && entry.MovementType == "Receipt")).Take(take).ToListAsync(ct);

    public Task<StockMovement?> TrackedReceiptAsync(int movementId, CancellationToken ct) =>
        db.StockMovements.SingleOrDefaultAsync(
            entry => entry.StockMovementId == movementId && entry.MovementType == "Receipt", ct);

    public Task<List<ProductCostFact>> CostsAsync(CancellationToken ct) =>
        db.StockMovements.AsNoTracking().GroupBy(entry => entry.ProductId)
            .Select(group => new ProductCostFact(
                group.Sum(entry => (long)entry.QuantityDelta),
                group.Sum(entry => entry.MovementType == "Receipt" ? (long)entry.QuantityDelta : 0),
                group.Sum(entry => entry.MovementType == "Receipt" ? entry.QuantityDelta * (entry.UnitCost ?? 0) : 0)))
            .ToListAsync(ct);

    public void Remove(StockMovement movement) => db.StockMovements.Remove(movement);

    public void Add(Product product) => db.Products.Add(product);

    public void Add(StockMovement movement) => db.StockMovements.Add(movement);

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct) =>
        db.Database.BeginTransactionAsync(ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private IQueryable<ReceiptFact> Receipts(IQueryable<StockMovement> query) =>
        query.Where(entry => entry.MovementType == "Receipt" || entry.MovementType == "Adjust")
            .OrderByDescending(entry => entry.CreatedAtUtc).ThenByDescending(entry => entry.StockMovementId)
            .Select(entry => new ReceiptFact(entry.StockMovementId, entry.Note, entry.CreatedAtUtc,
                entry.SupplierName, entry.Product.ProductName, entry.QuantityDelta, entry.UnitCost,
                entry.CreatedByUser.DisplayName, entry.ProductId));

    private IQueryable<ManagerProductRow> Rows(IQueryable<Product> query) =>
        query.OrderBy(product => product.CategoryCode).ThenBy(product => product.ProductName)
            .ThenBy(product => product.ProductId)
            .Select(product => new ManagerProductRow(
                product.ProductId, product.ProductCode, product.ProductName, product.CategoryCode,
                product.Description, product.ListPrice, product.SalePrice,
                db.StockMovements.Where(entry => entry.ProductId == product.ProductId)
                    .Sum(entry => (long)entry.QuantityDelta),
                product.IsActive, product.IsAvailableAtPos, product.IsAvailableOnline,
                db.StockMovements.Where(entry => entry.ProductId == product.ProductId && entry.MovementType == "Receipt")
                    .OrderByDescending(entry => entry.CreatedAtUtc).ThenByDescending(entry => entry.StockMovementId)
                    .Select(entry => entry.SupplierName).FirstOrDefault(), product.ImageUrl));
}
