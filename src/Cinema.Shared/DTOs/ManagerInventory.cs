namespace Cinema.Shared.DTOs;

public static class ManagerProductCategory
{
    public static readonly IReadOnlyList<string> All = new[] { "Combo", "Popcorn", "Drink", "Snack" };

    public static string Display(string category) => category switch
    {
        "Combo" => "Combo",
        "Popcorn" => "Bắp",
        "Drink" => "Đồ uống",
        "Snack" => "Đồ ăn vặt",
        _ => category
    };
}

/// <summary>Stock là tồn thực tế = tổng mọi biến động kho (nhập, bán, trả, điều chỉnh).</summary>
public sealed record ManagerProductRow(int Id, string Code, string Name, string Category, string? Description,
    decimal ListPrice, decimal? SalePrice, long Stock, bool IsActive, bool IsAvailableAtPos, string? LastSupplier)
{
    public decimal PosPrice => SalePrice ?? ListPrice;
    public decimal Discount => SalePrice is { } sale ? ListPrice - sale : 0;
}

public sealed record ManagerProductInput(string? Code, string Name, string Category, string? Description,
    decimal ListPrice, decimal? SalePrice, bool IsAvailableAtPos, bool IsActive);

public sealed record ManagerProductPriceInput(decimal ListPrice, decimal? SalePrice, bool IsAvailableAtPos);

/// <summary>Chọn ProductId cho món có sẵn, hoặc NewProductName + NewProductCategory để tạo món mới.</summary>
public sealed record ManagerImportLine(int? ProductId, string? NewProductName, string? NewProductCategory,
    int Quantity, decimal UnitCost);

public sealed record ManagerImportInput(string SupplierName, string? Note, IReadOnlyList<ManagerImportLine> Lines);

public sealed record ManagerReceiptRow(int MovementId, string Code, DateTimeOffset Time, string Supplier,
    string Product, int Quantity, decimal UnitCost, string CreatedBy)
{
    public decimal Total => Quantity * UnitCost;
}

public sealed record ManagerImportResult(string Code, IReadOnlyList<ManagerReceiptRow> Lines);
