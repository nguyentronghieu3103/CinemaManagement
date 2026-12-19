using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Hệ thống &amp; API ngoài, nhật ký lỗi, bảo trì dữ liệu, sao lưu &amp; phục hồi CSDL (chỉ Admin).</summary>
[Route(AdminApiControllerBase.Prefix)]
public sealed class AdminSystemController(AdminSystemService system, AdminSystemStatusService status,
    AdminErrorLogStore errorLog, BrandingStore branding, VnpayReconciliationService reconciliation) : AdminApiControllerBase
{
    [HttpPost("settings/logo")]
    [RequestSizeLimit(BrandingStore.MaxBytes + 64 * 1024)]
    public Task<IActionResult> UploadLogo(IFormFile? file, CancellationToken ct) =>
        RunNoContentAsync(async _ =>
        {
            if (await branding.SaveLogoAsync(file, ct) is { } error)
                throw BusinessRuleException.Invalid("invalid_logo", error);
        });

    [HttpGet("system/status")]
    public Task<IActionResult> Status(CancellationToken ct) => RunAsync(_ => status.CheckAsync(ct));

    [HttpGet("vnpay/reviews")]
    public Task<IActionResult> VnpayReviews(CancellationToken ct) => RunAsync(_ => reconciliation.ListAsync(ct));

    [HttpPost("vnpay/reviews/{id:guid}/resolve")]
    public Task<IActionResult> ResolveVnpay(Guid id, VnpayReviewResolution input, CancellationToken ct) =>
        RunNoContentAsync(actor => reconciliation.ResolveAsync(id, actor, input, ct));

    [HttpGet("legacy-web-payments")]
    public Task<IActionResult> LegacyWebPayments(CancellationToken ct) => RunAsync(_ => reconciliation.ListLegacyAsync(ct));

    [HttpPost("legacy-web-payments/{id:int}/resolve")]
    public Task<IActionResult> ResolveLegacyWebPayment(int id, LegacyWebPaymentResolution input, CancellationToken ct) =>
        RunNoContentAsync(actor => reconciliation.ResolveLegacyAsync(id, actor, input, ct));

    /// <summary>date (yyyy-MM-dd, giờ máy chủ) bỏ trống = các lỗi gần nhất kể từ lần khởi động server.</summary>
    [HttpGet("error-logs")]
    public Task<IActionResult> ErrorLogs([FromQuery] DateOnly? date, [FromQuery] string? level,
        [FromQuery] string? search, [FromQuery] int take = 200) =>
        RunAsync(_ => Task.FromResult(errorLog.Query(date, level, search, take)));

    [HttpGet("maintenance/integrity")]
    public Task<IActionResult> Integrity(CancellationToken ct) => RunAsync(_ => system.IntegrityAsync(ct));

    [HttpPost("maintenance/cleanup")]
    public Task<IActionResult> Cleanup(AdminReauthInput input, CancellationToken ct) =>
        RunAsync(actor => system.CleanupAsync(actor, input, ct));

    [HttpGet("backups")]
    public Task<IActionResult> Backups(CancellationToken ct) => RunAsync(_ => system.BackupsAsync(ct));

    [HttpPost("backups")]
    public Task<IActionResult> Backup(CancellationToken ct) => RunAsync(actor => system.BackupAsync(actor, ct));

    [HttpPost("backups/{id:int}/restore")]
    public Task<IActionResult> Restore(int id, AdminReauthInput input, CancellationToken ct) =>
        RunNoContentAsync(actor => system.RestoreAsync(actor, id, input, ct));

    [HttpDelete("backups/{id:int}")]
    public Task<IActionResult> DeleteBackupFile(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => system.DeleteBackupFileAsync(actor, id, ct));
}
