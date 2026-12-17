using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Danh mục bắp nước, giá bán tại quầy và phiếu nhập kho.</summary>
public sealed class InventoryService(ProductRepository products)
{
    private const decimal MaxPrice = 100_000_000m;
    private const int MaxImportLines = 50;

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
            ListPrice = input.ListPrice,
            SalePrice = input.SalePrice,
            IsActive = true,
            IsAvailableAtPos = true,
            IsAvailableOnline = true
        };
        products.Add(product);
        await products.SaveAsync(ct);
        await ApplyFlagsAfterInsertAsync(product, input.IsActive, input.IsAvailableAtPos, ct);
        return await RowAsync(product.ProductId, ct);
    }

    public async Task<ManagerProductRow> UpdateAsync(int id, ManagerProductInput input, CancellationToken ct)
    {
        var clean = Validate(input);
        var product = await TrackedAsync(id, ct);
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
        product.ListPrice = input.ListPrice;
        product.SalePrice = input.SalePrice;
        product.IsActive = input.IsActive;
        product.IsAvailableAtPos = input.IsActive && input.IsAvailableAtPos;
        await products.SaveAsync(ct);
        return await RowAsync(id, ct);
    }

    /// <summary>Đổi giá niêm yết, giá khuyến mãi và công tắc bán tại POS. Giá mới áp dụng cho lượt giữ ghế kế tiếp.</summary>
    public async Task<ManagerProductRow> UpdatePriceAsync(int id, ManagerProductPriceInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_price", "Thiếu thông tin giá.");
        ValidatePrice(input.ListPrice, input.SalePrice);
        var product = await TrackedAsync(id, ct);
        // Tick "Mở bán tại POS" là đủ để bán lại món, kể cả món từng bị ngừng kinh doanh.
        if (input.IsAvailableAtPos)
            product.IsActive = true;

        product.ListPrice = input.ListPrice;
        product.SalePrice = input.SalePrice;
        product.IsAvailableAtPos = input.IsAvailableAtPos;
        await products.SaveAsync(ct);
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
        if (input!.Lines is not { Count: > 0 } lines || lines.Count > MaxImportLines || lines.Any(line => line is null))
            throw BusinessRuleException.Invalid("invalid_lines", $"Phiếu nhập cần từ 1 đến {MaxImportLines} dòng hàng.");
        string? note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

        foreach (var line in lines)
        {
            if (line.Quantity is <= 0 or > 1_000_000)
                throw BusinessRuleException.Invalid("invalid_quantity", "Số lượng nhập phải từ 1 đến 1.000.000.");
            if (line.UnitCost < 0 || line.UnitCost > MaxPrice || line.UnitCost != decimal.Truncate(line.UnitCost))
                throw BusinessRuleException.Invalid("invalid_cost", "Đơn giá nhập phải là số nguyên không âm.");
            if (line.ProductId is null && (string.IsNullOrWhiteSpace(line.NewProductName) ||
                                           !ManagerProductCategory.All.Contains(line.NewProductCategory ?? string.Empty)))
                throw BusinessRuleException.Invalid("invalid_product", "Mỗi dòng phải chọn món có sẵn hoặc nhập tên và nhóm món mới.");
        }

        var existingIds = lines.Where(line => line.ProductId is not null).Select(line => line.ProductId!.Value)
            .Distinct().ToArray();
        if (existingIds.Length > 0 && (await products.ExistingIdsAsync(existingIds, ct)).Count != existingIds.Length)
            throw BusinessRuleException.NotFound("product_not_found", "Có món không còn tồn tại. Hãy tải lại danh mục.");

        string code = $"PN-{DateTime.UtcNow.Add(CinemaLocalTime.Offset):yyMMddHHmmss}";
        string movementNote = note is null ? code : $"{code} - {note}";
        if (movementNote.Length > 400)
            movementNote = movementNote[..400];

        var movements = new List<StockMovement>();
        await using (var transaction = await products.BeginTransactionAsync(ct))
        {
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
                if (name.Length > 160)
                    name = name[..160];
                var product = new Product
                {
                    ProductCode = await NextCodeAsync(line.NewProductCategory!, ct, created.Select(item => item.ProductCode)),
                    ProductName = name,
                    CategoryCode = line.NewProductCategory!,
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
    /// Cột IsActive/IsAvailableAtPos có giá trị mặc định 1 trong CSDL; EF bỏ qua giá trị false khi INSERT.
    /// Vì vậy cập nhật lại cờ ngay sau khi thêm.
    /// </summary>
    private async Task ApplyFlagsAfterInsertAsync(Product product, bool isActive, bool atPos, CancellationToken ct)
    {
        if (isActive && atPos)
            return;
        product.IsActive = isActive;
        product.IsAvailableAtPos = isActive && atPos;
        await products.SaveAsync(ct);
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

    private static (string Name, string Category, string? Description) Validate(ManagerProductInput input)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_product", "Thiếu thông tin món.");
        string name = input.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 160)
            throw BusinessRuleException.Invalid("invalid_name", "Tên món bắt buộc, tối đa 160 ký tự.");
        if (!ManagerProductCategory.All.Contains(input.Category ?? string.Empty))
            throw BusinessRuleException.Invalid("invalid_category", "Nhóm món chỉ gồm Combo, Bắp, Đồ uống hoặc Đồ ăn vặt.");
        string? description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        if (description is { Length: > 400 })
            throw BusinessRuleException.Invalid("invalid_description", "Mô tả tối đa 400 ký tự.");
        ValidatePrice(input.ListPrice, input.SalePrice);
        return (name, input.Category!, description);
    }

    private static void ValidatePrice(decimal listPrice, decimal? salePrice)
    {
        if (listPrice <= 0 || listPrice > MaxPrice || listPrice != decimal.Truncate(listPrice))
            throw BusinessRuleException.Invalid("invalid_price", "Giá niêm yết phải là số nguyên lớn hơn 0 đ.");
        if (salePrice is { } sale && (sale < 0 || sale > listPrice || sale != decimal.Truncate(sale)))
            throw BusinessRuleException.Invalid("invalid_price", "Giá khuyến mãi phải từ 0 đến giá niêm yết.");
    }

    private static ManagerReceiptRow Receipt(ReceiptFact fact)
    {
        string code = fact.Note is { Length: > 0 } note && note.StartsWith("PN-", StringComparison.Ordinal)
            ? note.Split(' ', 2)[0]
            : $"NK-{fact.MovementId}";
        return new ManagerReceiptRow(fact.MovementId, code,
            new DateTimeOffset(DateTime.SpecifyKind(fact.CreatedAtUtc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset),
            fact.Supplier, fact.Product, fact.Quantity, fact.UnitCost, fact.CreatedBy);
    }
}
