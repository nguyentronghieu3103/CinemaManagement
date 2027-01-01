using System.Security.Cryptography;
using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Danh mục bắp nước, giá bán tại quầy và phiếu nhập kho.</summary>
public sealed class InventoryService(ProductRepository products, ReportRepository reports,
    PosConcessionService concessions, CinemaDbContext db)
{
    private const decimal MaxPrice = 100_000_000m;
    private const string ReceiptEntity = "StockReceipt";
    private const string ReceiptCorrected = "StockReceiptCorrected";
    private const string ReceiptCancelled = "StockReceiptCancelled";

    public async Task<List<ManagerProductRow>> ListAsync(string? supplier, CancellationToken ct)
    {
        var rows = await products.ListAsync(ct);
        return string.IsNullOrWhiteSpace(supplier)
            ? rows
            : rows.Where(row => string.Equals(row.LastSupplier, supplier.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public Task<List<string>> SuppliersAsync(CancellationToken ct) => products.SuppliersAsync(ct);

    /// <summary>Các lần nhập của một món, không gồm dòng điều chỉnh.</summary>
    public async Task<List<ManagerReceiptRow>> ReceiptsAsync(int productId, int take, CancellationToken ct) =>
        (await products.ProductReceiptsAsync(productId, Math.Clamp(take, 1, 500), ct)).Select(Receipt).ToList();

    /// <summary>
    /// Lịch sử kho theo ngày Việt Nam: nhập hàng, điều chỉnh tồn (sổ kho) và mỗi lần sửa, hủy phiếu (nhật ký).
    /// </summary>
    public async Task<ManagerStockHistory> HistoryAsync(string? kind, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        kind = string.IsNullOrWhiteSpace(kind) ? null : kind.Trim();
        if (kind is not null && !ManagerStockEntryKind.All.Contains(kind))
            throw BusinessRuleException.Invalid("invalid_kind", "Loại lịch sử kho không hợp lệ.");
        if (from == DateOnly.MinValue || to == DateOnly.MaxValue)
            throw BusinessRuleException.Invalid("invalid_range", "Khoảng ngày nằm ngoài giới hạn hỗ trợ.");
        if (from > to)
            throw BusinessRuleException.Invalid("invalid_range", "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");
        DateTime? fromUtc = from is { } first ? ReportService.ToUtc(first) : null;
        DateTime? toUtc = to is { } last ? ReportService.ToUtc(last.AddDays(1)) : null;
        const int take = ManagerStockHistory.MaxRows + 1;

        var rows = new List<ManagerReceiptRow>();
        if (kind is null or ManagerStockEntryKind.Corrected or ManagerStockEntryKind.Cancelled)
        {
            string? action = kind switch
            {
                ManagerStockEntryKind.Corrected => ReceiptCorrected,
                ManagerStockEntryKind.Cancelled => ReceiptCancelled,
                _ => null
            };
            rows.AddRange((await products.ReceiptChangesAsync(ReceiptEntity, action, fromUtc, toUtc, take, ct)).Select(ReceiptChange));
        }
        if (kind is null or ManagerStockEntryKind.Receipt or ManagerStockEntryKind.Adjust)
            rows.AddRange((await products.HistoryAsync(kind, fromUtc, toUtc, take, ct)).Select(Receipt));

        return new ManagerStockHistory(rows.OrderByDescending(row => row.Time).Take(ManagerStockHistory.MaxRows).ToList(),
            rows.Count > ManagerStockHistory.MaxRows);
    }

    /// <summary>
    /// Tiền nhập, tiền bán và giá trị hàng còn kho từ trước đến nay. Hàng còn kho tính theo giá nhập bình quân từng món,
    /// nên hàng hỏng hay mất tự làm giảm lời, còn hàng chưa bán thì không.
    /// </summary>
    public async Task<ManagerConcessionTotals> TotalsAsync(CancellationToken ct)
    {
        var costs = await products.CostsAsync(ct);
        decimal stockValue = costs.Where(item => item.ReceivedQuantity > 0)
            .Sum(item => item.Stock * item.ReceivedCost / item.ReceivedQuantity);
        return new ManagerConcessionTotals(costs.Sum(item => item.ReceivedCost),
            await reports.ConcessionRevenueAsync(ct), Math.Round(stockValue, MidpointRounding.AwayFromZero));
    }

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
    /// Đưa tồn về số đếm thực tế bằng một dòng Adjust, giữ nguyên các phiếu nhập cũ và tiền nhập.
    /// Dành cho hao hụt thật; phiếu nhập gõ sai thì dùng CorrectReceiptAsync.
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
        if (delta < 0)
            await EnsureNotHeldAsync(row, input.ActualStock, ct);

        products.Add(new StockMovement
        {
            ProductId = id, MovementType = "Adjust", QuantityDelta = (int)delta, Note = reason, CreatedByUserId = actor
        });
        await products.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return await RowAsync(id, ct);
    }

    /// <summary>
    /// Sửa thẳng dòng phiếu nhập gõ sai nên cả tồn kho lẫn tiền nhập đều đúng lại, kể cả trong ngày nhập cũ.
    /// Số cũ được giữ trong ghi chú của dòng và trong nhật ký. Số lượng 0 thì xóa dòng, chỉ còn trong nhật ký.
    /// </summary>
    public async Task<ManagerProductRow> CorrectReceiptAsync(int movementId, int actor, ManagerReceiptCorrectionInput input,
        CancellationToken ct)
    {
        string reason = input?.Reason?.Trim() ?? string.Empty;
        if (reason.Length is 0 or > ManagerReceiptCorrectionInput.MaxReasonLength)
            throw BusinessRuleException.Invalid("reason_required",
                $"Nhập lý do sửa phiếu (tối đa {ManagerReceiptCorrectionInput.MaxReasonLength} ký tự).");
        if (input!.Quantity != 0)
            ValidateReceiptLine(input.Quantity, input.UnitCost);

        await using var transaction = await products.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
        var receipt = await products.TrackedReceiptAsync(movementId, ct)
            ?? throw BusinessRuleException.NotFound("receipt_not_found", "Không tìm thấy dòng phiếu nhập này. Hãy tải lại.");
        decimal oldCost = receipt.UnitCost ?? 0;
        if (receipt.QuantityDelta != input.ExpectedQuantity || oldCost != input.ExpectedUnitCost)
            throw new BusinessRuleException("receipt_changed", "Phiếu nhập này vừa được người khác sửa. Hãy tải lại rồi thử lại.");
        bool cancelled = input.Quantity == 0;
        if (!cancelled && input.Quantity == receipt.QuantityDelta && input.UnitCost == oldCost)
            throw BusinessRuleException.Invalid("receipt_unchanged", "Số lượng và giá nhập chưa thay đổi.");

        var row = await RowAsync(receipt.ProductId, ct);
        long stock = row.Stock + input.Quantity - receipt.QuantityDelta;
        if (stock < 0)
            throw new BusinessRuleException("stock_sold",
                $"Chỉ còn {row.Stock:N0} phần trong kho nên phiếu này phải từ {receipt.QuantityDelta - row.Stock:N0} trở lên.");
        if (stock < row.Stock)
            await EnsureNotHeldAsync(row, stock, ct);

        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = DateTime.UtcNow,
            ActionCode = cancelled ? ReceiptCancelled : ReceiptCorrected,
            EntityType = ReceiptEntity, EntityKey = ReceiptCode(receipt.StockMovementId, receipt.Note),
            DetailsJson = JsonSerializer.Serialize(new
            {
                name = row.Name,
                quantity = $"{receipt.QuantityDelta:N0} → {input.Quantity:N0}",
                unitCost = $"{oldCost:N0} → {(cancelled ? oldCost : input.UnitCost):N0}",
                reason
            })
        });
        if (cancelled)
        {
            products.Remove(receipt);
        }
        else
        {
            receipt.Note = CorrectionNote(receipt, input, reason);
            receipt.QuantityDelta = input.Quantity;
            receipt.UnitCost = input.UnitCost;
        }
        await products.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return await RowAsync(row.Id, ct);
    }

    /// <summary>Nối số cũ và lý do vào ghi chú. Quá 400 ký tự thì bỏ bớt phần cũ, vẫn giữ mã phiếu ở đầu.</summary>
    private static string CorrectionNote(StockMovement receipt, ManagerReceiptCorrectionInput input, string reason)
    {
        const int maxLength = 400;
        string change = $"Đã sửa {receipt.QuantityDelta:N0} × {receipt.UnitCost ?? 0:N0} đ thành " +
                        $"{input.Quantity:N0} × {input.UnitCost:N0} đ: {reason}";
        string old = receipt.Note?.Trim() ?? string.Empty;
        if (old.Length == 0)
            return change;
        string code = old.Split(' ', 2)[0];
        string full = old == code && code.StartsWith("PN-", StringComparison.Ordinal) ? $"{code} - {change}" : $"{old}; {change}";
        if (full.Length <= maxLength)
            return full;
        return code.StartsWith("PN-", StringComparison.Ordinal) ? $"{code} - {change}" : change;
    }

    private async Task EnsureNotHeldAsync(ManagerProductRow row, long newStock, CancellationToken ct)
    {
        long available = await concessions.Catalog(DateTime.UtcNow, SaleChannel.Any, [row.Id])
            .Select(product => product.AvailableQuantity).SingleAsync(ct);
        long held = row.Stock - available;
        if (newStock < held)
            throw new BusinessRuleException("stock_held",
                $"Đang có {held:N0} phần được giữ trong đơn chờ thanh toán. Chờ vài phút rồi thử lại.");
    }

    private static void ValidateReceiptLine(int quantity, decimal unitCost)
    {
        if (quantity is <= 0 or > 1_000_000)
            throw BusinessRuleException.Invalid("invalid_quantity", "Số lượng nhập phải từ 1 đến 1.000.000.");
        if (unitCost < 0 || unitCost > MaxPrice || unitCost != decimal.Truncate(unitCost))
            throw BusinessRuleException.Invalid("invalid_cost", "Đơn giá nhập phải là số nguyên không âm.");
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
            ValidateReceiptLine(line.Quantity, line.UnitCost);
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
        string code = fact.UnitCost is null ? $"DC-{fact.MovementId}" : ReceiptCode(fact.MovementId, fact.Note);
        string? receiptNote = fact.UnitCost is null ? null : fact.Note;
        if (receiptNote == code)
            receiptNote = null;
        else if (receiptNote?.StartsWith(code + " - ", StringComparison.Ordinal) == true)
            receiptNote = receiptNote[(code.Length + 3)..];
        return new ManagerReceiptRow(fact.MovementId, code, LocalTime(fact.CreatedAtUtc),
            fact.Supplier ?? fact.Note ?? string.Empty, fact.Product, fact.Quantity, fact.UnitCost, fact.CreatedBy, receiptNote, fact.ProductId,
            fact.UnitCost is null ? ManagerStockEntryKind.Adjust : ManagerStockEntryKind.Receipt);
    }

    /// <summary>Đọc lại chi tiết do CorrectReceiptAsync ghi: quantity và unitCost có dạng "1.000 → 100".</summary>
    private static ManagerReceiptRow ReceiptChange(StockAuditFact fact)
    {
        using var details = JsonDocument.Parse(fact.Details ?? "{}");
        string Text(string name) => details.RootElement.TryGetProperty(name, out var value) ? value.GetString() ?? string.Empty : string.Empty;
        var (oldQuantity, quantity) = Change(Text("quantity"));
        var (oldCost, cost) = Change(Text("unitCost"));
        return new ManagerReceiptRow(0, fact.Code, LocalTime(fact.OccurredAtUtc), Text("reason"), Text("name"),
            (int)quantity, cost, fact.Actor ?? "—",
            Kind: fact.Action == ReceiptCancelled ? ManagerStockEntryKind.Cancelled : ManagerStockEntryKind.Corrected,
            OldQuantity: (int)oldQuantity, OldUnitCost: oldCost);
    }

    /// <summary>Chỉ lấy chữ số vì dấu phân cách hàng nghìn tùy ngôn ngữ của máy chủ.</summary>
    private static (long Old, long New) Change(string text)
    {
        string[] parts = text.Split('→');
        return (Number(parts[0]), Number(parts[^1]));

        static long Number(string part) =>
            long.TryParse(string.Concat(part.Where(char.IsAsciiDigit)), out long value) ? value : 0;
    }

    private static DateTimeOffset LocalTime(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);

    private static string ReceiptCode(int movementId, string? note) =>
        note?.StartsWith("PN-", StringComparison.Ordinal) == true ? note.Split(' ', 2)[0] : $"NK-{movementId}";
}
