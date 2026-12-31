using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/pos/ai")]
[Authorize(Policy = InternalAuth.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalPosAiController(PosAiAssistantService aiService) : ControllerBase
{
    [HttpPost("quick-order")]
    public async Task<ActionResult<PosAiQuickOrderResult>> QuickOrder(
        [FromBody] PosAiQuickOrderRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out int employeeId))
            return Forbid();

        return Ok(await aiService.QuickOrderAsync(employeeId, request, ct));
    }

    [HttpPost("shift-variance")]
    public async Task<ActionResult<PosAiShiftVarianceResult>> AnalyzeShiftVariance(
        [FromBody] PosAiShiftVarianceRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out int employeeId))
            return Forbid();

        return Ok(await aiService.AnalyzeShiftVarianceAsync(employeeId, request, ct));
    }

    [HttpPost("upsell")]
    public async Task<ActionResult<PosAiUpsellResult>> SuggestUpsell(
        [FromBody] PosAiUpsellRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out int employeeId))
            return Forbid();

        return Ok(await aiService.SuggestUpsellAsync(employeeId, request, ct));
    }

    [HttpPost("draft-note")]
    public async Task<ActionResult<PosAiDraftNoteResult>> DraftNote(
        [FromBody] PosAiDraftNoteRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out int employeeId))
            return Forbid();

        return Ok(await aiService.DraftNoteAsync(employeeId, request, ct));
    }

    [HttpPost("chat")]
    public async Task<ActionResult<PosAiChatResult>> Chat(
        [FromBody] PosAiChatRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out int employeeId))
            return Forbid();

        return Ok(await aiService.ChatAsync(employeeId, request, ct));
    }

    [HttpPost("parse-member")]
    public async Task<ActionResult<PosAiParseMemberResult>> ParseMember(
        [FromBody] PosAiParseMemberRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out _))
            return Forbid();

        return Ok(await aiService.ParseMemberAsync(request, ct));
    }

    [HttpPost("feedback")]
    public async Task<IActionResult> Feedback(
        [FromBody] PosAiFeedbackRequest request,
        CancellationToken ct)
    {
        if (!TryGetEmployeeId(out int employeeId))
            return Forbid();

        await aiService.RecordFeedbackAsync(employeeId, request, ct);
        return NoContent();
    }

    private bool TryGetEmployeeId(out int employeeId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out employeeId);
}
