using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cinema.DAL.Repositories;

public sealed record ReceiptFact(int MovementId, string? Note, DateTime CreatedAtUtc, string? Supplier,
    string Product, int Quantity, decimal? UnitCost, string CreatedBy);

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

    public Task<List<ReceiptFact>> ReceiptsAsync(int take, CancellationToken ct) =>
        Receipts(db.StockMovements.AsNoTracking()).Take(take).ToListAsync(ct);

    public Task<List<ReceiptFact>> ReceiptsAsync(IReadOnlyCollection<int> movementIds, CancellationToken ct) =>
        Receipts(db.StockMovements.AsNoTracking().Where(entry => movementIds.Contains(entry.StockMovementId)))
            .ToListAsync(ct);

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
                entry.CreatedByUser.DisplayName));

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
