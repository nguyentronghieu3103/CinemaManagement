using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[Route(ManagerRoutes.Prefix + "/inventory")]
public sealed class ManagerInventoryController(InventoryService inventory) : ManagerApiControllerBase
{
    [HttpGet("products")]
    public Task<IActionResult> Products([FromQuery] string? supplier, CancellationToken ct) =>
        RunAsync(_ => inventory.ListAsync(supplier, ct));

    [HttpPost("products")]
    public Task<IActionResult> Create(ManagerProductInput input, CancellationToken ct) =>
        RunAsync(_ => inventory.CreateAsync(input, ct));

    [HttpPut("products/{id:int}")]
    public Task<IActionResult> Update(int id, ManagerProductInput input, CancellationToken ct) =>
        RunAsync(_ => inventory.UpdateAsync(id, input, ct));

    [HttpPut("products/{id:int}/sale")]
    public Task<IActionResult> SetSale(int id, ManagerProductSaleInput input, CancellationToken ct) =>
        RunAsync(_ => inventory.SetSaleAsync(id, input, ct));

    [HttpPut("products/{id:int}/stock")]
    public Task<IActionResult> AdjustStock(int id, ManagerStockAdjustInput input, CancellationToken ct) =>
        RunAsync(actor => inventory.AdjustStockAsync(id, actor, input, ct));

    /// <summary>Ngừng kinh doanh (xóa mềm) vì món đã có trong hóa đơn và sổ kho.</summary>
    [HttpDelete("products/{id:int}")]
    public Task<IActionResult> Deactivate(int id, CancellationToken ct) =>
        RunAsync(_ => inventory.DeactivateAsync(id, ct));

    [HttpGet("suppliers")]
    public Task<IActionResult> Suppliers(CancellationToken ct) => RunAsync(_ => inventory.SuppliersAsync(ct));

    [HttpGet("receipts")]
    public Task<IActionResult> Receipts([FromQuery] int productId, [FromQuery] int take = 100, CancellationToken ct = default) =>
        RunAsync(_ => inventory.ReceiptsAsync(productId, take, ct));

    /// <summary>Lịch sử kho, lọc theo loại và ngày Việt Nam. Bỏ trống để lấy tất cả.</summary>
    [HttpGet("history")]
    public Task<IActionResult> History([FromQuery] string? kind, [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate,
        CancellationToken ct) => RunAsync(_ => inventory.HistoryAsync(kind, fromDate, toDate, ct));

    /// <summary>Sửa dòng phiếu nhập gõ sai: tồn kho và tiền nhập cùng đổi theo.</summary>
    [HttpPut("receipts/{id:int}")]
    public Task<IActionResult> CorrectReceipt(int id, ManagerReceiptCorrectionInput input, CancellationToken ct) =>
        RunAsync(actor => inventory.CorrectReceiptAsync(id, actor, input, ct));

    [HttpGet("totals")]
    public Task<IActionResult> Totals(CancellationToken ct) => RunAsync(_ => inventory.TotalsAsync(ct));

    [HttpPost("import")]
    public Task<IActionResult> Import(ManagerImportInput input, CancellationToken ct) =>
        RunAsync(actor => inventory.ImportAsync(actor, input, ct));
}
