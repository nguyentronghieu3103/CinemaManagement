using System.Security.Cryptography;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Danh mục bắp nước, giá bán tại quầy và phiếu nhập kho.</summary>
public sealed class InventoryService(ProductRepository products, PosConcessionService concessions, CinemaDbContext db)
{
    private const decimal MaxPrice = 100_000_000m;

    public async Task<List<ManagerProductRow>> ListAsync(string? supplier, CancellationToken ct)
    {
        var rows = await products.ListAsync(ct);
        return string.IsNullOrWhiteSpace(supplier)
            ? rows
            : rows.Where(row => string.Equals(row.LastSupplier, supplier.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public Task<List<string>> SuppliersAsync(CancellationToken ct) => products.SuppliersAsync(ct);

    public async Task<List<ManagerReceiptRow>> ReceiptsAsync(int take, CancellationToken ct) =>
        (await products.ReceiptsAsync(Math.Clamp(take, 1, 500), ct)).Select(Receipt).ToList();

    public async Task<ManagerProductRow> CreateAsync(ManagerProductInput input, CancellationToken ct)
    {
        var clean = Validate(input);
        string code = string.IsNullOrWhiteSpace(input.Code)
            ? await NextCodeAsync(clean.Category, ct)
            : input.Code.Trim().ToUpperInvariant();
        if (code.Length > 24)
            throw BusinessRuleException.Invalid("invalid_code", "Mã món tối đa 24 ký tự.");
        if (await products.CodeExistsAsync(code, null, ct))
            throw new BusinessRuleException("duplicate_code", $"Mã món {code} đã tồn tại.");

        var product = new Product
        {
            ProductCode = code,
            ProductName = clean.Name,
            CategoryCode = clean.Category,
            Description = clean.Description,
            ImageUrl = clean.ImageUrl,
            ListPrice = input.ListPrice,
            SalePrice = input.SalePrice,
            IsActive = true,
            IsAvailableAtPos = true,
            IsAvailableOnline = true
        };
        await using var transaction = await products.BeginTransactionAsync(ct);
        await EnsureNewNamesAsync([clean.Name], null, ct);
        products.Add(product);
        await products.SaveAsync(ct);
        await ApplyFlagsAfterInsertAsync(product, input, ct);
        await transaction.CommitAsync(ct);
        return await RowAsync(product.ProductId, ct);
    }

    public async Task<ManagerProductRow> UpdateAsync(int id, ManagerProductInput input, CancellationToken ct)
    {
        var clean = Validate(input);
        await using var transaction = await products.BeginTransactionAsync(ct);
        var product = await TrackedAsync(id, ct);
        // Chỉ kiểm tra khi đổi tên, để món đã lỡ trùng tên từ trước vẫn sửa được giá.
        if (!ManagerProductName.Same(product.ProductName, clean.Name))
            await EnsureNewNamesAsync([clean.Name], id, ct);
        if (!string.IsNullOrWhiteSpace(input.Code))
        {
            string code = input.Code.Trim().ToUpperInvariant();
            if (code.Length > 24)
                throw BusinessRuleException.Invalid("invalid_code", "Mã món tối đa 24 ký tự.");
            if (code != product.ProductCode && await products.CodeExistsAsync(code, id, ct))
                throw new BusinessRuleException("duplicate_code", $"Mã món {code} đã tồn tại.");
            product.ProductCode = code;
        }

        product.ProductName = clean.Name;
        product.CategoryCode = clean.Category;
        product.Description = clean.Description;
        if (input.ImageUrl is not null)
            product.ImageUrl = clean.ImageUrl;
        product.ListPrice = input.ListPrice;
        product.SalePrice = input.SalePrice;
        SetSale(product, input.IsActive, input.IsAvailableAtPos, input.IsAvailableOnline);
        await products.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return await RowAsync(id, ct);
    }

    /// <summary>Bật hoặc tắt bán món ở quầy và trên web, giữ nguyên giá.</summary>
    public async Task<ManagerProductRow> SetSaleAsync(int id, ManagerProductSaleInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_sale", "Thiếu trạng thái bán.");
        var product = await TrackedAsync(id, ct);
        // Chỉ đòi giá khi mở bán thêm, để luôn ngừng bán được món đang có giá 0 đ.
        bool opening = input.AtPos && !(product.IsActive && product.IsAvailableAtPos) ||
                       input.Online && !(product.IsActive && product.IsAvailableOnline);
        ValidatePrice(product.ListPrice, product.SalePrice, opening);
        SetSale(product, product.IsActive, input.AtPos, input.Online);
        await products.SaveAsync(ct);
        return await RowAsync(id, ct);
    }

    /// <summary>
    /// Đưa tồn về số đếm thực tế bằng một dòng Adjust, giữ nguyên các phiếu nhập cũ.
    /// Dùng chung khóa kho với quầy và web để không bán chồng lên số đang điều chỉnh.
    /// </summary>
    public async Task<ManagerProductRow> AdjustStockAsync(int id, int actor, ManagerStockAdjustInput input, CancellationToken ct)
    {
        string reason = input?.Reason?.Trim() ?? string.Empty;
        if (reason.Length is 0 or > 400)
            throw BusinessRuleException.Invalid("reason_required", "Nhập lý do điều chỉnh tồn (tối đa 400 ký tự).");
        if (input!.ActualStock is < 0 or > 10_000_000)
            throw BusinessRuleException.Invalid("invalid_quantity", "Số đếm thực tế phải từ 0 đến 10.000.000.");

        await using var transaction = await products.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
        var row = await RowAsync(id, ct);
        if (row.Stock != input.ExpectedStock)
            throw new BusinessRuleException("stock_changed",
                $"Tồn vừa thay đổi thành {row.Stock:N0}. Tải lại danh sách, đếm lại rồi nhập lần nữa.");
        long delta = input.ActualStock - row.Stock;
        if (delta == 0)
            throw BusinessRuleException.Invalid("stock_unchanged", "Số đếm thực tế đang bằng tồn trên hệ thống.");
        long available = await concessions.Catalog(DateTime.UtcNow, SaleChannel.Any, [id])
            .Select(product => product.AvailableQuantity).SingleAsync(ct);
        long held = row.Stock - available;
        if (delta < 0 && input.ActualStock < held)
            throw new BusinessRuleException("stock_held",
                $"Đang có {held:N0} phần được giữ trong đơn chờ thanh toán. Chờ vài phút rồi thử lại.");

        products.Add(new StockMovement
        {
            ProductId = id, MovementType = "Adjust", QuantityDelta = (int)delta, Note = reason, CreatedByUserId = actor
        });
        await products.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return await RowAsync(id, ct);
    }

    /// <summary>Không xóa cứng vì món đã nằm trong hóa đơn và sổ kho. Chỉ ngừng kinh doanh.</summary>
    public async Task<ManagerProductRow> DeactivateAsync(int id, CancellationToken ct)
    {
        var product = await TrackedAsync(id, ct);
        product.IsActive = false;
        product.IsAvailableAtPos = false;
        product.IsAvailableOnline = false;
        await products.SaveAsync(ct);
        return await RowAsync(id, ct);
    }

    /// <summary>
    /// Lập phiếu nhập: tạo món mới nếu cần rồi ghi các dòng biến động kho loại Receipt trong một transaction.
    /// Tồn kho = tổng biến động nên số nhập được cộng ngay vào tồn thực tế.
    /// </summary>
    public async Task<ManagerImportResult> ImportAsync(int actor, ManagerImportInput input, CancellationToken ct)
    {
        string supplier = input?.SupplierName?.Trim() ?? string.Empty;
        if (supplier.Length is 0 or > 160)
            throw BusinessRuleException.Invalid("invalid_supplier", "Nhập tên nhà cung cấp (tối đa 160 ký tự).");
        if (input!.Lines is not { Count: > 0 } lines || lines.Count > ManagerImportInput.MaxLines || lines.Any(line => line is null))
            throw BusinessRuleException.Invalid("invalid_lines", $"Phiếu nhập cần từ 1 đến {ManagerImportInput.MaxLines} dòng hàng.");
        string? note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (note is { Length: > ManagerImportInput.MaxNoteLength })
            throw BusinessRuleException.Invalid("invalid_note", $"Ghi chú phiếu nhập tối đa {ManagerImportInput.MaxNoteLength} ký tự.");

        foreach (var line in lines)
        {
            if (line.Quantity is <= 0 or > 1_000_000)
                throw BusinessRuleException.Invalid("invalid_quantity", "Số lượng nhập phải từ 1 đến 1.000.000.");
            if (line.UnitCost < 0 || line.UnitCost > MaxPrice || line.UnitCost != decimal.Truncate(line.UnitCost))
                throw BusinessRuleException.Invalid("invalid_cost", "Đơn giá nhập phải là số nguyên không âm.");
            if (line.ProductId is null && (string.IsNullOrWhiteSpace(line.NewProductName) ||
                                           !ManagerProductCategory.All.Contains(line.NewProductCategory ?? string.Empty)))
                throw BusinessRuleException.Invalid("invalid_product", "Mỗi dòng phải chọn món có sẵn hoặc nhập tên và nhóm món mới.");
            if (line.ProductId is null && line.NewProductName!.Trim().Length > ManagerProductName.MaxLength)
                throw BusinessRuleException.Invalid("invalid_name", $"Tên món tối đa {ManagerProductName.MaxLength} ký tự.");
        }

        var existingIds = lines.Where(line => line.ProductId is not null).Select(line => line.ProductId!.Value)
            .Distinct().ToArray();
        if (existingIds.Length > 0 && (await products.ExistingIdsAsync(existingIds, ct)).Count != existingIds.Length)
            throw BusinessRuleException.NotFound("product_not_found", "Có món không còn tồn tại. Hãy tải lại danh mục.");

        // Đuôi ngẫu nhiên để hai phiếu lưu trong cùng một giây không trùng mã.
        string code = $"PN-{DateTime.UtcNow.Add(CinemaLocalTime.Offset):yyMMddHHmmss}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(2))}";
        string movementNote = note is null ? code : $"{code} - {note}";

        var movements = new List<StockMovement>();
        await using (var transaction = await products.BeginTransactionAsync(ct))
        {
            var newNames = lines.Where(line => line.ProductId is null).Select(line => line.NewProductName!.Trim()).ToArray();
            if (newNames.Length > 0)
                await EnsureNewNamesAsync(newNames, null, ct);
            var created = new List<Product>();
            var productIds = new List<int>();
            foreach (var line in lines)
            {
                if (line.ProductId is int productId)
                {
                    productIds.Add(productId);
                    continue;
                }

                string name = line.NewProductName!.Trim();
                var details = ValidateProductDetails(line.NewProductDescription, line.NewProductImageUrl);
                var product = new Product
                {
                    ProductCode = await NextCodeAsync(line.NewProductCategory!, ct, created.Select(item => item.ProductCode)),
                    ProductName = name,
                    CategoryCode = line.NewProductCategory!,
                    Description = details.Description,
                    ImageUrl = details.ImageUrl,
                    ListPrice = 0,
                    IsActive = true,
                    IsAvailableAtPos = true,
                    IsAvailableOnline = true
                };
                products.Add(product);
                created.Add(product);
                productIds.Add(-created.Count);
            }

            if (created.Count > 0)
            {
                await products.SaveAsync(ct);
                // Món mới chưa có giá bán: tắt bán ở POS/online cho đến khi Quản lý đặt giá.
                foreach (var product in created)
                {
                    product.IsAvailableAtPos = false;
                    product.IsAvailableOnline = false;
                }
            }

            for (int i = 0; i < lines.Count; i++)
            {
                int productId = productIds[i] > 0 ? productIds[i] : created[-productIds[i] - 1].ProductId;
                var movement = new StockMovement
                {
                    ProductId = productId,
                    MovementType = "Receipt",
                    QuantityDelta = lines[i].Quantity,
                    UnitCost = lines[i].UnitCost,
                    SupplierName = supplier,
                    Note = movementNote,
                    CreatedByUserId = actor
                };
                products.Add(movement);
                movements.Add(movement);
            }

            await products.SaveAsync(ct);
            await transaction.CommitAsync(ct);
        }

        var rows = await products.ReceiptsAsync(movements.Select(item => item.StockMovementId).ToArray(), ct);
        return new ManagerImportResult(code, rows.Select(Receipt).ToList());
    }

    private async Task<ManagerProductRow> RowAsync(int id, CancellationToken ct) =>
        await products.RowAsync(id, ct)
        ?? throw BusinessRuleException.NotFound("product_not_found", "Không tìm thấy món.");

    private async Task<Product> TrackedAsync(int id, CancellationToken ct) =>
        await products.TrackedAsync(id, ct)
        ?? throw BusinessRuleException.NotFound("product_not_found", "Không tìm thấy món.");

    /// <summary>
    /// Báo lỗi khi tên trùng món đã có hoặc trùng nhau trong cùng phiếu. Gọi trong transaction:
    /// khóa giữ đến khi commit nên hai máy không cùng lúc tạo ra một tên.
    /// </summary>
    private async Task EnsureNewNamesAsync(IReadOnlyList<string> names, int? exceptId, CancellationToken ct)
    {
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.ProductNames", ct);
        var existing = await products.NamesAsync(ct);
        for (int i = 0; i < names.Count; i++)
        {
            string name = names[i];
            if (existing.FirstOrDefault(item => item.Id != exceptId && ManagerProductName.Same(item.Name, name)) is { } match)
                throw new BusinessRuleException("duplicate_name", $"Món \"{match.Name}\" đã có trong danh mục (mã {match.Code}).");
            if (names.Take(i).Any(other => ManagerProductName.Same(other, name)))
                throw new BusinessRuleException("duplicate_name", $"Món mới \"{name}\" bị nhập hai lần trong phiếu.");
        }
    }

    /// <summary>
    /// Cột IsActive/IsAvailableAtPos có giá trị mặc định 1 trong CSDL; EF bỏ qua giá trị false khi INSERT.
    /// Vì vậy cập nhật lại cờ ngay sau khi thêm.
    /// </summary>
    private async Task ApplyFlagsAfterInsertAsync(Product product, ManagerProductInput input, CancellationToken ct)
    {
        if (input is { IsActive: true, IsAvailableAtPos: true, IsAvailableOnline: true })
            return;
        SetSale(product, input.IsActive, input.IsAvailableAtPos, input.IsAvailableOnline);
        await products.SaveAsync(ct);
    }

    /// <summary>Bật bán ở một nơi là đủ để món kinh doanh lại, kể cả món từng bị ngừng.</summary>
    private static void SetSale(Product product, bool isActive, bool atPos, bool online)
    {
        product.IsActive = isActive || atPos || online;
        product.IsAvailableAtPos = atPos;
        product.IsAvailableOnline = online;
    }

    private async Task<string> NextCodeAsync(string category, CancellationToken ct, IEnumerable<string>? reserved = null)
    {
        string prefix = category switch
        {
            "Combo" => "CB",
            "Popcorn" => "BP",
            "Drink" => "DR",
            _ => "SN"
        };
        var used = new HashSet<string>(await products.CodesWithPrefixAsync(prefix, ct), StringComparer.OrdinalIgnoreCase);
        if (reserved is not null)
            used.UnionWith(reserved);
        for (int number = used.Count + 1; ; number++)
        {
            string code = $"{prefix}{number:D3}";
            if (!used.Contains(code))
                return code;
        }
    }

    private static (string Name, string Category, string? Description, string? ImageUrl) Validate(ManagerProductInput input)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_product", "Thiếu thông tin món.");
        string name = input.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 160)
            throw BusinessRuleException.Invalid("invalid_name", "Tên món bắt buộc, tối đa 160 ký tự.");
        if (!ManagerProductCategory.All.Contains(input.Category ?? string.Empty))
            throw BusinessRuleException.Invalid("invalid_category", "Nhóm món chỉ gồm Combo, Bắp, Đồ uống hoặc Đồ ăn vặt.");
        var details = ValidateProductDetails(input.Description, input.ImageUrl);
        ValidatePrice(input.ListPrice, input.SalePrice, input.IsAvailableAtPos || input.IsAvailableOnline);
        return (name, input.Category!, details.Description, details.ImageUrl);
    }

    private static (string? Description, string? ImageUrl) ValidateProductDetails(string? description, string? imageUrl)
    {
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (description is { Length: > 400 })
            throw BusinessRuleException.Invalid("invalid_description", "Mô tả tối đa 400 ký tự.");
        imageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        if (imageUrl is not null && (imageUrl.Length > 1000 || imageUrl.Contains('\\') ||
                imageUrl.Any(char.IsControl) || !IsProductImageUrl(imageUrl)))
            throw BusinessRuleException.Invalid("invalid_image_url",
                "Ảnh món phải là đường dẫn HTTP/HTTPS hoặc đường dẫn nội bộ bắt đầu bằng /, tối đa 1000 ký tự.");
        return (description, imageUrl);
    }

    private static bool IsProductImageUrl(string value) =>
        value.Length > 1 && value[0] == '/' && value[1] != '/' ||
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" &&
        uri.Host.Length > 0 && uri.UserInfo.Length == 0;

    private static void ValidatePrice(decimal listPrice, decimal? salePrice, bool onSale)
    {
        if (onSale && listPrice == 0)
            throw BusinessRuleException.Invalid("price_missing", "Món chưa có giá bán. Nhập giá lớn hơn 0 đ trước khi mở bán.");
        if (listPrice < 0 || listPrice > MaxPrice || listPrice != decimal.Truncate(listPrice))
            throw BusinessRuleException.Invalid("invalid_price", "Giá niêm yết phải là số nguyên không âm.");
        if (salePrice is { } sale && (sale < 0 || sale > listPrice || sale != decimal.Truncate(sale)))
            throw BusinessRuleException.Invalid("invalid_price", "Giá khuyến mãi phải từ 0 đến giá niêm yết.");
        if (onSale && salePrice == 0)
            throw BusinessRuleException.Invalid("price_missing", "Giá sau giảm phải lớn hơn 0 đ khi món đang mở bán.");
    }

    private static ManagerReceiptRow Receipt(ReceiptFact fact)
    {
        string code = fact.UnitCost is not null && fact.Note is { Length: > 0 } note && note.StartsWith("PN-", StringComparison.Ordinal)
            ? note.Split(' ', 2)[0]
            : fact.UnitCost is null ? $"DC-{fact.MovementId}" : $"NK-{fact.MovementId}";
        string? receiptNote = fact.UnitCost is null ? null : fact.Note;
        if (receiptNote == code)
            receiptNote = null;
        else if (receiptNote?.StartsWith(code + " - ", StringComparison.Ordinal) == true)
            receiptNote = receiptNote[(code.Length + 3)..];
        return new ManagerReceiptRow(fact.MovementId, code,
            new DateTimeOffset(DateTime.SpecifyKind(fact.CreatedAtUtc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset),
            fact.Supplier ?? $"Điều chỉnh: {fact.Note}", fact.Product, fact.Quantity, fact.UnitCost, fact.CreatedBy, receiptNote);
    }
}
