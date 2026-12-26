using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/pos/orders")]
[Authorize(Policy = InternalAuth.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalOrdersController(PosOrderService orders, VnpayReconciliationService vnpay) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> List([FromQuery] PosOrderQuery query, CancellationToken ct) =>
        RunAsync(async _ => await orders.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public Task<IActionResult> Get(int id, CancellationToken ct) =>
        RunAsync(async actor => await orders.GetAsync(id, actor, ct));

    /// <summary>Tra trạng thái giao dịch VNPAY để trả lời khách. Chỉ xem.</summary>
    [HttpGet("vnpay")]
    public Task<IActionResult> LookupVnpay(string? search, CancellationToken ct) =>
        RunAsync(async _ => await vnpay.LookupAsync(search, ct));

    [HttpPost("{id:int}/refunds")]
    public Task<IActionResult> RequestRefund(int id, PosRefundInput input, CancellationToken ct) =>
        RunAsync(async actor =>
        {
            await orders.RequestAsync(id, actor, input, ct);
            return await orders.GetAsync(id, actor, ct);
        });

    [HttpPost("{id:int}/refund-payout")]
    public Task<IActionResult> Settle(int id, PosRefundPayout input, CancellationToken ct) =>
        RunAsync(async actor =>
        {
            await orders.SettleAsync(id, actor, input, ct);
            return await orders.GetAsync(id, actor, ct);
        });

    [HttpPost("{id:int}/delivered")]
    public Task<IActionResult> MarkDelivered(int id, CancellationToken ct) =>
        RunAsync(async actor =>
        {
            await orders.MarkProductsDeliveredAsync(id, ct);
            return await orders.GetAsync(id, actor, ct);
        });

    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("~/api/internal/pos/refunds")]
    public Task<IActionResult> Queue(int page = 1, CancellationToken ct = default) =>
        RunAsync(async _ => await orders.QueueAsync(page, ct));

    /// <summary>Số khoản hoàn đang chờ duyệt, cho chuông của Quản lý và Admin.</summary>
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("~/api/internal/pos/refunds/pending-count")]
    public Task<IActionResult> PendingCount(CancellationToken ct) =>
        RunAsync(async _ => await orders.PendingCountAsync(ct));

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost("~/api/internal/pos/refunds/{refundId:int}/review")]
    public Task<IActionResult> Review(int refundId, PosRefundReview input, CancellationToken ct) =>
        RunAsync(async actor =>
        {
            int orderId = await orders.ReviewAsync(refundId, actor, input, ct);
            return await orders.GetAsync(orderId, actor, ct);
        });

    /// <summary>Mọi khoản do rạp gây ra mà người đang đăng nhập được chọn để duyệt cùng lúc.</summary>
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("~/api/internal/pos/refunds/batch")]
    public Task<IActionResult> Batchable(CancellationToken ct) =>
        RunAsync(async actor => await orders.BatchableAsync(actor, ct));

    [Authorize(Roles = "Manager,Admin")]
    [HttpPost("~/api/internal/pos/refunds/batch")]
    public Task<IActionResult> ApproveBatch(PosRefundBatch input, CancellationToken ct) =>
        RunAsync(async actor => await orders.ApproveBatchAsync(actor, input, ct));

    /// <summary>
    /// Có người khác duyệt được khoản hoàn mà người đang đăng nhập sắp tạo không. Nằm ngoài nhóm pos/refunds
    /// vì Quản lý không có quyền duyệt vẫn cần được cảnh báo khi khóa ghế hoặc hủy suất.
    /// </summary>
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("~/api/internal/refund-reviewers/other")]
    public Task<IActionResult> HasOtherReviewer(CancellationToken ct) =>
        RunAsync(async actor => await orders.HasOtherReviewerAsync(actor, ct));

    private async Task<IActionResult> RunAsync(Func<int, Task<object>> action)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor))
            return Unauthorized();
        try
        {
            return Ok(await action(actor));
        }
        catch (PosPaymentException ex)
        {
            int status = ex.Code switch
            {
                "invoice_not_found" or "refund_not_found" => 404,
                "reason_required" or "reference_required" or "value_too_long" or "invalid_batch" or "invalid_search" => 400,
                _ => 409
            };
            return Problem(statusCode: status, detail: ex.Message, extensions: new Dictionary<string, object?>
                { ["code"] = ex.Code });
        }
        catch (Exception ex) when (InternalPosController.IsWriteConflict(ex))
        {
            return Problem(statusCode: 409, detail: "Dữ liệu hóa đơn đang thay đổi. Hãy tải lại trước khi xác nhận.",
                extensions: new Dictionary<string, object?> { ["code"] = "order_changed" });
        }
    }
}
