using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Đối soát các giao dịch VNPAY chưa rõ kết quả.</summary>
[Route(ManagerRoutes.Prefix + "/vnpay/reviews")]
public sealed class ManagerVnpayController(VnpayReconciliationService reconciliation) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) => RunAsync(_ => reconciliation.ListAsync(ct));

    [HttpPost("{id:guid}/resolve")]
    public Task<IActionResult> Resolve(Guid id, VnpayReviewResolution input, CancellationToken ct) =>
        RunNoContentAsync(actor => reconciliation.ResolveAsync(id, actor, input, ct));
}
