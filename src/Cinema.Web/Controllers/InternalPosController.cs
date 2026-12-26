using System.Globalization;
using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/pos/showtimes")]
[Authorize(Policy = InternalAuth.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalPosController(PosShowtimeService showtimes, PosSeatHoldService holds,
    PosConcessionService concessions, PosCheckoutService checkout, PosDemoQrOptions demo, VnpaySandbox vnpay) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PosMovieShowtimes>>> GetShowtimes(
        [FromQuery] string? date, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
            day == DateOnly.MinValue || day == DateOnly.MaxValue)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                detail: "Cần ngày chiếu hợp lệ theo định dạng yyyy-MM-dd.");
        }

        return Ok(await showtimes.GetShowtimesAsync(day, ct));
    }

    [HttpGet("{showtimeId:int}/seats")]
    public async Task<ActionResult<PosShowtimeSeatMap>> GetSeatMap(int showtimeId, CancellationToken ct)
    {
        var map = await showtimes.GetSeatMapAsync(showtimeId, ct);
        return map is null ? NotFound() : Ok(map);
    }

    [HttpGet("~/api/internal/pos/concessions")]
    public async Task<ActionResult<IReadOnlyList<PosConcessionProduct>>> GetConcessions(int? orderId, CancellationToken ct) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId)
            ? Ok(await concessions.GetCatalogAsync(employeeId, orderId, ct)) : Forbid();

    /// <summary>Tạo đơn chỉ bán bắp nước, không cần suất chiếu và ghế.</summary>
    [HttpPut("~/api/internal/pos/concessions/holds/{draftKey:guid}")]
    public Task<ActionResult<PosSeatHold>> HoldProducts(Guid draftKey, PosSeatHoldRequest request, CancellationToken ct) =>
        RunHoldAsync(employeeId => holds.HoldProductsAsync(employeeId, draftKey, request, ct));

    [HttpDelete("~/api/internal/pos/concessions/holds/{draftKey:guid}")]
    public Task<IActionResult> ReleaseProducts(Guid draftKey, CancellationToken ct) =>
        RunReleaseAsync(employeeId => holds.ReleaseProductsAsync(employeeId, draftKey, ct));

    [HttpGet("~/api/internal/pos/members/by-phone")]
    public async Task<IActionResult> FindMember(string? phone, CancellationToken ct)
    {
        if (phone is not { Length: 10 } || phone[0] != '0' || !phone.All(char.IsAsciiDigit))
            return HoldProblem(400, "invalid_phone", "Nhập số điện thoại 10 chữ số, bắt đầu bằng 0.");

        try
        {
            var member = await checkout.FindMemberAsync(phone, ct);
            return member is null ? NoContent() : Ok(member);
        }
        catch (PosPaymentException ex)
        {
            return HoldProblem(409, ex.Code, ex.Message);
        }
    }

    [HttpPost("~/api/internal/pos/orders/{orderId:int}/pay-cash")]
    public Task<IActionResult> PayCash(int orderId, PosCashPayment payment, CancellationToken ct) =>
        RunPaymentAsync(async employeeId => await checkout.PayCashAsync(employeeId, orderId, payment, demo.Enabled, ct));

    [HttpGet("~/api/internal/pos/orders/{orderId:int}/payment-status")]
    public Task<IActionResult> PaymentStatus(int orderId, CancellationToken ct) =>
        RunPaymentAsync(async employeeId => await checkout.GetStatusAsync(employeeId, orderId, ct));

    [HttpPost("~/api/internal/pos/orders/{orderId:int}/vnpay")]
    public Task<IActionResult> CreateVnpayQr(int orderId, PosQrPayment payment, CancellationToken ct) =>
        RunPaymentAsync(async employeeId =>
        {
            if (!vnpay.IsConfigured)
                throw new PosPaymentException("vnpay_not_configured",
                    "VNPAY Sandbox chưa được cấu hình trên máy chủ.");

            var attempt = await checkout.StartVnpayAsync(employeeId, orderId, payment, ct);
            return new PosVnpayQr(vnpay.BuildCheckoutUrl(attempt, HttpContext.Connection.RemoteIpAddress),
                attempt.OrderCode, attempt.Amount, attempt.AttemptId);
        });

    /// <summary>Khách đổi ý: hủy mã QR, giữ nguyên ghế để thu tiền mặt.</summary>
    [HttpDelete("~/api/internal/pos/orders/{orderId:int}/vnpay")]
    public Task<IActionResult> CancelVnpayQr(int orderId, Guid? attemptId, CancellationToken ct) =>
        RunPaymentAsync(async employeeId => await checkout.CancelVnpayAsync(employeeId, orderId, attemptId, ct));

    [HttpPost("~/api/internal/pos/orders/{orderId:int}/demo-qr")]
    public Task<IActionResult> CreateDemoQr(int orderId, PosQrPayment payment, CancellationToken ct) =>
        RunPaymentAsync(async employeeId =>
        {
            var origin = demo.GetCheckoutOrigin() ?? throw new PosPaymentException("demo_address_unavailable",
                "Điện thoại chưa truy cập được máy chủ. Chạy cấu hình Cinema.WinForms + QR demo và kết nối cùng Wi-Fi.");
            var attempt = await checkout.StartDemoAsync(employeeId, orderId, payment, ct);
            return new PosDemoQr($"{origin}/demo/pay/{attempt.AttemptId:N}", attempt.OrderCode, attempt.Amount);
        }, requireDemo: true);

    [HttpDelete("~/api/internal/pos/orders/{orderId:int}/demo-qr")]
    public Task<IActionResult> CancelDemoQr(int orderId, CancellationToken ct) =>
        RunPaymentAsync(async employeeId => await checkout.CancelDemoAsync(employeeId, orderId, ct), requireDemo: true);

    private async Task<IActionResult> RunPaymentAsync(Func<int, Task<object>> action, bool requireDemo = false)
    {
        if (requireDemo && !demo.Enabled)
            return HoldProblem(409, "demo_disabled", "Chế độ QR thử chưa được bật. Chạy cấu hình Cinema.WinForms + QR demo.");
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId))
            return Forbid();

        try
        {
            return Ok(await action(employeeId));
        }
        catch (PosPaymentException ex)
        {
            int status = ex.Code == "order_not_found" ? 404 : ex.Code == "invalid_cash" ? 400 : 409;
            return HoldProblem(status, ex.Code, ex.Message);
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            return HoldProblem(503, "try_again", "Máy chủ đang xử lý đơn. Vui lòng thử lại.");
        }
    }

    [HttpPost("{showtimeId:int}/seat-selection")]
    public async Task<IActionResult> ValidateSeatSelection(int showtimeId, PosSeatHoldRequest request, CancellationToken ct)
    {
        var result = await showtimes.ValidateSelectionAsync(showtimeId, request.Seats, ct);
        return result.Failure == PosHoldFailure.None ? NoContent() : HoldProblem(result);
    }

    [HttpPut("{showtimeId:int}/holds/{draftKey:guid}")]
    public Task<ActionResult<PosSeatHold>> HoldSeats(int showtimeId, Guid draftKey,
        PosSeatHoldRequest request, CancellationToken ct) =>
        RunHoldAsync(employeeId => holds.HoldAsync(employeeId, showtimeId, draftKey, request, ct));

    private async Task<ActionResult<PosSeatHold>> RunHoldAsync(Func<int, Task<PosHoldResult>> hold)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId))
            return Forbid();

        try
        {
            var result = await hold(employeeId);
            return result.Hold is { } held ? Ok(held) : HoldProblem(result);
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            return HoldProblem(503, "try_again", "Máy chủ đang xử lý đơn. Vui lòng bấm Tiếp tục lại.");
        }
    }

    private ObjectResult HoldProblem(PosHoldResult result) => result.Failure switch
    {
        PosHoldFailure.InvalidSelection => HoldProblem(400, "invalid_selection", "Danh sách ghế hoặc sản phẩm không hợp lệ."),
        PosHoldFailure.ShowtimeClosed => HoldProblem(409, "showtime_closed", "Suất chiếu không còn mở bán."),
        PosHoldFailure.NoOpenShift => HoldProblem(409, "no_open_shift", "Cần mở ca trước khi bán."),
        PosHoldFailure.HoldExpired => HoldProblem(409, "hold_expired", "Đã hết thời gian giữ ghế."),
        PosHoldFailure.SeatsUnavailable => HoldProblem(409, "seats_unavailable",
            "Một hoặc nhiều ghế vừa không còn trống. Vui lòng chọn lại.", result.SeatIds),
        PosHoldFailure.SeatGap => HoldProblem(409, "seat_gap",
            "Không được chừa ghế trống giữa các ghế đã chọn trong cùng hàng.", result.SeatIds),
        PosHoldFailure.PriceMissing => HoldProblem(409, "price_missing", "Một hoặc nhiều ghế chưa có giá vé."),
        PosHoldFailure.SeatLayoutChanged => HoldProblem(409, "seat_layout_changed",
            "Sơ đồ hoặc loại ghế vừa thay đổi. Vui lòng chọn lại ghế."),
        PosHoldFailure.PriceChanged => HoldProblem(409, "price_changed", "Giá vé đã thay đổi. Vui lòng kiểm tra lại tạm tính."),
        PosHoldFailure.ProductUnavailable => HoldProblem(409, "product_unavailable",
            "Một hoặc nhiều món vừa hết hàng hoặc còn ít hơn số lượng đã chọn. Vui lòng kiểm tra lại."),
        PosHoldFailure.ProductPriceChanged => HoldProblem(409, "product_price_changed",
            "Giá bắp nước đã thay đổi. Vui lòng kiểm tra lại giỏ hàng."),
        _ => HoldProblem(409, "draft_unavailable", "Đơn nháp không còn khả dụng. Vui lòng thử lại.")
    };

    [HttpDelete("{showtimeId:int}/holds/{draftKey:guid}")]
    public Task<IActionResult> ReleaseSeats(int showtimeId, Guid draftKey, CancellationToken ct) =>
        RunReleaseAsync(employeeId => holds.ReleaseAsync(employeeId, showtimeId, draftKey, ct));

    private async Task<IActionResult> RunReleaseAsync(Func<int, Task<bool>> release)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId))
            return Forbid();

        try
        {
            return await release(employeeId)
                ? NoContent()
                : HoldProblem(409, "already_paid", "Đơn đã thanh toán.");
        }
        catch (PosPaymentException ex)
        {
            return HoldProblem(409, ex.Code, ex.Message);
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            return HoldProblem(503, "try_again", "Chưa nhả được ghế. Vui lòng thử lại.");
        }
    }

    private ObjectResult HoldProblem(int status, string code, string detail, IReadOnlyList<int>? seatIds = null)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        if (seatIds is not null)
            extensions.Add("seatIds", seatIds);
        return Problem(statusCode: status, detail: detail, extensions: extensions);
    }

    internal static bool IsWriteConflict(Exception ex) => ex is DbUpdateConcurrencyException ||
        (ex as SqlException ?? ex.InnerException as SqlException)?.Number is 1205 or 1222 or 2601 or 2627 or 51201;
}
