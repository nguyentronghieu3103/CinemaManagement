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

/// <summary>So tên món dùng chung cho form và server: bỏ qua hoa thường và khoảng trắng thừa, vẫn phân biệt dấu.</summary>
public static class ManagerProductName
{
    public const int MaxLength = 160;

    public static bool Same(string? left, string? right) =>
        string.Equals(Key(left), Key(right), StringComparison.OrdinalIgnoreCase);

    private static string Key(string? name) => string.Join(' ',
        (name ?? string.Empty).Normalize().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>Stock là tồn thực tế = tổng mọi biến động kho (nhập, bán, trả, điều chỉnh).</summary>
public sealed record ManagerProductRow(int Id, string Code, string Name, string Category, string? Description,
    decimal ListPrice, decimal? SalePrice, long Stock, bool IsActive, bool IsAvailableAtPos, bool IsAvailableOnline,
    string? LastSupplier, string? ImageUrl = null)
{
    public decimal PosPrice => SalePrice ?? ListPrice;
    public bool SellsAtPos => IsActive && IsAvailableAtPos;
    public bool SellsOnline => IsActive && IsAvailableOnline;
    public decimal Discount => SalePrice is { } sale ? ListPrice - sale : 0;
}

/// <summary>When updating, null ImageUrl preserves the existing image and an empty string clears it.</summary>
public sealed record ManagerProductInput(string? Code, string Name, string Category, string? Description,
    decimal ListPrice, decimal? SalePrice, bool IsAvailableAtPos, bool IsAvailableOnline, bool IsActive,
    string? ImageUrl = null);

/// <summary>Hai công tắc bán độc lập, dùng chung một tồn kho.</summary>
public sealed record ManagerProductSaleInput(bool AtPos, bool Online);

/// <summary>ExpectedStock là tồn đang hiện trên màn hình, để không ghi đè khi tồn vừa thay đổi.</summary>
public sealed record ManagerStockAdjustInput(long ExpectedStock, long ActualStock, string? Reason);

/// <summary>Chọn ProductId cho món có sẵn, hoặc NewProductName + NewProductCategory để tạo món mới.</summary>
public sealed record ManagerImportLine(int? ProductId, string? NewProductName, string? NewProductCategory,
    int Quantity, decimal UnitCost, string? NewProductDescription = null, string? NewProductImageUrl = null);

public sealed record ManagerImportInput(string SupplierName, string? Note, IReadOnlyList<ManagerImportLine> Lines)
{
    public const int MaxLines = 50;
    // StockMovements.Note stores the 20-character receipt code and the " - " separator before the note.
    public const int MaxNoteLength = 377;
}

/// <summary>Một phiếu nhập, hoặc một lần điều chỉnh tồn (UnitCost = null, Supplier là lý do).</summary>
public sealed record ManagerReceiptRow(int MovementId, string Code, DateTimeOffset Time, string Supplier,
    string Product, int Quantity, decimal? UnitCost, string CreatedBy, string? Note = null)
{
    public decimal? Total => Quantity * UnitCost;
}

public sealed record ManagerImportResult(string Code, IReadOnlyList<ManagerReceiptRow> Lines);
