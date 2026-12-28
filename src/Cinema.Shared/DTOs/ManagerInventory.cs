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

/// <summary>
/// Sửa một dòng phiếu nhập bị gõ sai, tiền nhập tính lại theo số mới. Quantity = 0 là hủy hẳn dòng đó.
/// Hai số Expected là số đang hiện trên màn hình, để không ghi đè lần sửa của người khác.
/// </summary>
public sealed record ManagerReceiptCorrectionInput(int ExpectedQuantity, decimal ExpectedUnitCost,
    int Quantity, decimal UnitCost, string? Reason)
{
    public const int MaxReasonLength = 200;
}

/// <summary>
/// Tổng tiền bắp nước từ trước đến nay. Sold đã trừ giảm giá và tiền hoàn cho khách.
/// StockValue là giá nhập của hàng còn trong kho: tiền đã chi nhưng hàng chưa bán nên chưa tính là lỗ.
/// </summary>
public sealed record ManagerConcessionTotals(decimal Purchased, decimal Sold, decimal StockValue)
{
    public decimal Profit => Sold - Purchased + StockValue;
}

/// <summary>Chọn ProductId cho món có sẵn, hoặc NewProductName + NewProductCategory để tạo món mới.</summary>
public sealed record ManagerImportLine(int? ProductId, string? NewProductName, string? NewProductCategory,
    int Quantity, decimal UnitCost, string? NewProductDescription = null, string? NewProductImageUrl = null);

public sealed record ManagerImportInput(string SupplierName, string? Note, IReadOnlyList<ManagerImportLine> Lines)
{
    public const int MaxLines = 50;
    // StockMovements.Note stores the 20-character receipt code and the " - " separator before the note.
    public const int MaxNoteLength = 377;
}

/// <summary>Loại dòng trong Lịch Sử Kho.</summary>
public static class ManagerStockEntryKind
{
    public const string Receipt = "Receipt";
    public const string Adjust = "Adjust";
    public const string Corrected = "Corrected";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = new[] { Receipt, Adjust, Corrected, Cancelled };

    public static string Display(string kind) => kind switch
    {
        Receipt => "Nhập hàng",
        Adjust => "Hao hụt / đếm lại",
        Corrected => "Sửa phiếu nhập",
        Cancelled => "Hủy dòng nhập",
        _ => kind
    };
}

/// <summary>HasMore: còn dòng cũ hơn chưa trả về vì quá giới hạn.</summary>
public sealed record ManagerStockHistory(IReadOnlyList<ManagerReceiptRow> Rows, bool HasMore)
{
    public const int MaxRows = 2000;
}

/// <summary>
/// Một dòng Lịch Sử Kho. Điều chỉnh tồn: UnitCost = null, Supplier là lý do.
/// Sửa hoặc hủy phiếu: Quantity, UnitCost là số mới, hai số Old là số trước khi sửa, Supplier là lý do.
/// Dòng sửa chỉ để xem lại, không cộng vào tiền nhập vì dòng nhập gốc đã mang số mới.
/// </summary>
public sealed record ManagerReceiptRow(int MovementId, string Code, DateTimeOffset Time, string Supplier,
    string Product, int Quantity, decimal? UnitCost, string CreatedBy, string? Note = null, int ProductId = 0,
    string Kind = ManagerStockEntryKind.Receipt, int? OldQuantity = null, decimal? OldUnitCost = null)
{
    public decimal? Total => Quantity * UnitCost;
}

public sealed record ManagerImportResult(string Code, IReadOnlyList<ManagerReceiptRow> Lines);
