using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

internal sealed class InternalPosApiClient(HttpClient http)
{
    private const string ShowtimesPath = "api/internal/pos/showtimes";
    private const string ConcessionsPath = "api/internal/pos/concessions";
    private const string CheckInPath = "api/internal/pos/check-in/sessions";
    private const string MembersPath = "api/internal/pos/members";

    /// <summary>Client API Quản lý dùng chung phiên đăng nhập (cookie) của client POS.</summary>
    internal InternalManagerApiClient CreateManagerClient() => new(http);
    internal InternalAdminApiClient CreateAdminClient() => new(http);

    private sealed record CinemaIdentity(string CinemaName);

    internal async Task<string?> GetCinemaNameAsync(CancellationToken ct) =>
        (await http.GetFromJsonAsync<CinemaIdentity>("api/customer/settings", ct))?.CinemaName;

    internal Task<byte[]?> GetLogoAsync(CancellationToken ct) => CinemaLogoApi.GetAsync(http, ct);

    internal async Task<PosMemberPage> GetMembersAsync(string search, string? tier, bool? active, int page, int size,
        CancellationToken ct) =>
        await http.GetFromJsonAsync<PosMemberPage>(
            $"{MembersPath}?search={Uri.EscapeDataString(search)}&tier={tier}&active={active}&page={page}&size={size}", ct)
        ?? throw new JsonException("Missing member list.");

    internal async Task<PosMemberActivityPage> GetMemberActivityAsync(int id, bool purchases, int page, CancellationToken ct) =>
        await http.GetFromJsonAsync<PosMemberActivityPage>(
            $"{MembersPath}/{id}/activity?purchases={purchases}&page={page}", ct)
        ?? throw new JsonException("Missing member activity.");

    internal async Task<PosMemberProfile> RegisterMemberAsync(PosMemberRegistration input, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(MembersPath, input, ct);
        return await ReadPaymentAsync<PosMemberProfile>(response, ct);
    }

    internal async Task<PosMemberProfile> EditMemberAsync(int id, PosMemberEdit input, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync($"{MembersPath}/{id}", input, ct);
        return await ReadPaymentAsync<PosMemberProfile>(response, ct);
    }

    internal async Task<PosCheckInSession[]> GetCheckInSessionsAsync(CancellationToken ct) =>
        await http.GetFromJsonAsync<PosCheckInSession[]>(CheckInPath, ct)
        ?? throw new JsonException("Missing POS check-in sessions.");

    internal async Task<PosTicketScanResult> CheckTicketAsync(int showtimeId, string code, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"{CheckInPath}/{showtimeId}/check", new PosTicketScanRequest(code), ct);
        return await ReadCheckInResultAsync(response, ct);
    }

    internal async Task<PosTicketScanResult> ConfirmTicketAsync(int showtimeId, long verificationId,
        IReadOnlyList<int>? ticketIds, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"{CheckInPath}/{showtimeId}/confirm/{verificationId}", new PosCheckInConfirmation(ticketIds), ct);
        return await ReadCheckInResultAsync(response, ct);
    }

    internal async Task<(PosCheckInSession? Session, PosSeatHoldProblem? Problem)> UndoCheckInAsync(int showtimeId,
        IReadOnlyList<long> scanIds, string reason, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"{CheckInPath}/{showtimeId}/undo", new PosCheckInUndoRequest(scanIds, reason), ct);
        if (!response.IsSuccessStatusCode)
            return (null, await ReadProblemAsync(response, ct));
        return (await response.Content.ReadFromJsonAsync<PosCheckInSession>(ct)
            ?? throw new JsonException("Missing POS check-in session."), null);
    }

    internal async Task<PosScanHistoryPage> GetCheckInHistoryAsync(int showtimeId, int page,
        PosScanHistoryFilter filter, string search, CancellationToken ct) =>
        await http.GetFromJsonAsync<PosScanHistoryPage>(
            $"{CheckInPath}/{showtimeId}/history?page={page}&filter={filter}&search={Uri.EscapeDataString(search)}", ct)
        ?? throw new JsonException("Missing POS check-in history.");

    private static async Task<PosTicketScanResult> ReadCheckInResultAsync(HttpResponseMessage response, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosTicketScanResult>(ct)
            ?? throw new JsonException("Missing POS check-in result.");
    }

    internal Uri? ResolvePosterUri(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(http.BaseAddress, url.Trim(), out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || uri.UserInfo.Length != 0)
        {
            return null;
        }

        return uri;
    }

    internal async Task<PosMovieShowtimes[]> GetShowtimesAsync(DateOnly date, CancellationToken ct) =>
        await http.GetFromJsonAsync<PosMovieShowtimes[]>(
            $"{ShowtimesPath}?date={date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", ct)
        ?? throw new JsonException("Missing POS showtime list.");

    internal async Task<PosAiQuickOrderResult> QuickOrderAiAsync(PosAiQuickOrderRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/quick-order", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosAiQuickOrderResult>(ct)
            ?? throw new JsonException("Missing POS AI quick-order response.");
    }

    internal async Task<PosAiShiftVarianceResult> AnalyzeShiftVarianceAiAsync(PosAiShiftVarianceRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/shift-variance", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosAiShiftVarianceResult>(ct)
            ?? throw new JsonException("Missing POS AI shift-variance response.");
    }

    internal async Task<PosAiUpsellResult> SuggestUpsellAiAsync(PosAiUpsellRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/upsell", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosAiUpsellResult>(ct)
            ?? throw new JsonException("Missing POS AI upsell response.");
    }

    internal async Task<PosAiDraftNoteResult> DraftNoteAiAsync(PosAiDraftNoteRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/draft-note", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosAiDraftNoteResult>(ct)
            ?? throw new JsonException("Missing POS AI draft-note response.");
    }

    internal async Task<PosAiChatResult> ChatAiAsync(PosAiChatRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/chat", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosAiChatResult>(ct)
            ?? throw new JsonException("Missing POS AI chat response.");
    }

    internal async Task<PosAiParseMemberResult> ParseMemberAiAsync(PosAiParseMemberRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/parse-member", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PosAiParseMemberResult>(ct)
            ?? throw new JsonException("Missing POS AI parse-member response.");
    }

    internal async Task SendAiFeedbackAsync(PosAiFeedbackRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/ai/feedback", request, ct);
        response.EnsureSuccessStatusCode();
    }

    internal async Task<PosShowtimeSeatMap> GetSeatMapAsync(int showtimeId, CancellationToken ct) =>
        await http.GetFromJsonAsync<PosShowtimeSeatMap>($"{ShowtimesPath}/{showtimeId}/seats", ct)
        ?? throw new JsonException("Missing POS seat map.");

    /// <summary>Đang sửa đơn nào thì gửi kèm đơn đó, để món đơn đang giữ không bị tính là hết hàng.</summary>
    internal async Task<PosConcessionProduct[]> GetConcessionsAsync(int? draftOrderId, CancellationToken ct) =>
        await http.GetFromJsonAsync<PosConcessionProduct[]>($"{ConcessionsPath}?orderId={draftOrderId}", ct)
        ?? throw new JsonException("Missing POS concession catalog.");

    internal async Task<PosSeatHoldProblem?> ValidateSeatsAsync(int showtimeId,
        PosSeatHoldRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"{ShowtimesPath}/{showtimeId}/seat-selection", request, ct);
        return response.IsSuccessStatusCode ? null : await ReadProblemAsync(response, ct);
    }

    internal async Task<(PosSeatHold? Hold, PosSeatHoldProblem? Problem)> HoldSeatsAsync(int? showtimeId,
        Guid draftKey, PosSeatHoldRequest request, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync(HoldPath(showtimeId, draftKey), request, ct);
        if (response.IsSuccessStatusCode)
        {
            return (await response.Content.ReadFromJsonAsync<PosSeatHold>(ct)
                ?? throw new JsonException("Missing POS seat hold."), null);
        }

        return (null, await ReadProblemAsync(response, ct));
    }

    private static async Task<PosSeatHoldProblem> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.ServiceUnavailable &&
            response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<PosSeatHoldProblem>(ct);
            if (problem?.Code is not null)
                return problem;
        }

        response.EnsureSuccessStatusCode();
        throw new JsonException("Unexpected POS seat hold response.");
    }

    internal async Task<bool> ReleaseSeatsAsync(int? showtimeId, Guid draftKey, CancellationToken ct)
    {
        using var response = await http.DeleteAsync(HoldPath(showtimeId, draftKey), ct);
        if (response.StatusCode == HttpStatusCode.Conflict &&
            (await ReadProblemAsync(response, ct)).Code == "already_paid")
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }

    internal async Task<PosMember?> FindMemberAsync(string phone, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/internal/pos/members/by-phone?phone={Uri.EscapeDataString(phone)}", ct);
        return response.StatusCode == HttpStatusCode.NoContent ? null : await ReadPaymentAsync<PosMember>(response, ct);
    }

    internal async Task<PosPaidSale> PayCashAsync(int orderId, PosCashPayment payment, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(OrderPath(orderId, "pay-cash"), payment, ct);
        return await ReadPaymentAsync<PosPaidSale>(response, ct);
    }

    internal async Task<PosVnpayQr> CreateVnpayQrAsync(int orderId, PosQrPayment payment, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(OrderPath(orderId, "vnpay"), payment, ct);
        return await ReadPaymentAsync<PosVnpayQr>(response, ct);
    }

    internal async Task<PosPaymentStatus> CancelVnpayQrAsync(int orderId, Guid? attemptId, CancellationToken ct)
    {
        string path = OrderPath(orderId, "vnpay");
        if (attemptId is Guid id)
            path += $"?attemptId={id:D}";
        using var response = await http.DeleteAsync(path, ct);
        return await ReadPaymentAsync<PosPaymentStatus>(response, ct);
    }

    internal async Task<PosVnpayLookupItem[]> LookupVnpayAsync(string search, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/internal/pos/orders/vnpay?search={Uri.EscapeDataString(search)}", ct);
        return await ReadPaymentAsync<PosVnpayLookupItem[]>(response, ct);
    }

    internal async Task<PosPaymentStatus> GetPaymentStatusAsync(int orderId, CancellationToken ct)
    {
        using var response = await http.GetAsync(OrderPath(orderId, "payment-status"), ct);
        return await ReadPaymentAsync<PosPaymentStatus>(response, ct);
    }

    internal async Task<PosOrderPage> ListOrdersAsync(PosOrderQuery filter, CancellationToken ct)
    {
        string search = Uri.EscapeDataString(filter.Search ?? string.Empty);
        using var response = await http.GetAsync($"api/internal/pos/orders?page={filter.Page}&search={search}" +
            $"&date={filter.Date:yyyy-MM-dd}&payment={filter.Payment}&status={filter.Status}", ct);
        return await ReadPaymentAsync<PosOrderPage>(response, ct);
    }

    internal async Task<PosOrderDetail> GetOrderAsync(int id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/internal/pos/orders/{id}", ct);
        return await ReadPaymentAsync<PosOrderDetail>(response, ct);
    }

    internal async Task<PosOrderDetail> RequestRefundAsync(int id, PosRefundInput input, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(OrderPath(id, "refunds"), input, ct);
        return await ReadPaymentAsync<PosOrderDetail>(response, ct);
    }

    internal async Task<PosOrderDetail> SettleRefundAsync(int id, PosRefundPayout input, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(OrderPath(id, "refund-payout"), input, ct);
        return await ReadPaymentAsync<PosOrderDetail>(response, ct);
    }

    internal async Task<PosOrderDetail> MarkProductsDeliveredAsync(int id, CancellationToken ct)
    {
        using var response = await http.PostAsync(OrderPath(id, "delivered"), null, ct);
        return await ReadPaymentAsync<PosOrderDetail>(response, ct);
    }

    internal async Task<PosRefundQueue> GetRefundQueueAsync(int page, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/internal/pos/refunds?page={page}", ct);
        return await ReadPaymentAsync<PosRefundQueue>(response, ct);
    }

    internal async Task<int> GetPendingRefundCountAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/internal/pos/refunds/pending-count", ct);
        return await ReadPaymentAsync<int>(response, ct);
    }

    internal async Task ReviewRefundAsync(int id, PosRefundReview input, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"api/internal/pos/refunds/{id}/review", input, ct);
        await ReadPaymentAsync<PosOrderDetail>(response, ct);
    }

    /// <summary>Mọi khoản do rạp gây ra mà người đang đăng nhập được duyệt cùng lúc, qua tất cả các trang.</summary>
    internal async Task<PosRefundPick[]> GetBatchableRefundsAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/internal/pos/refunds/batch", ct);
        return await ReadPaymentAsync<PosRefundPick[]>(response, ct);
    }

    internal async Task<PosRefundBatchResult> ApproveRefundsAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/pos/refunds/batch", new PosRefundBatch(ids), ct);
        return await ReadPaymentAsync<PosRefundBatchResult>(response, ct);
    }

    internal Task<PosShiftOverview> GetShiftOverviewAsync(CancellationToken ct) =>
        GetShiftAsync<PosShiftOverview>("my", ct);

    internal Task<PosShiftDetail> OpenShiftAsync(PosOpenShift input, CancellationToken ct) =>
        SaveShiftAsync<PosShiftDetail, PosOpenShift>("open", input, ct);

    internal Task<PosShiftDetail> UpdateOpeningCashAsync(int id, decimal openingCash, CancellationToken ct) =>
        SaveShiftAsync<PosShiftDetail, PosOpeningCash>($"{id}/opening-cash", new(openingCash), ct);

    internal Task<PosShiftDetail> GetShiftHandoverAsync(int id, CancellationToken ct) =>
        GetShiftAsync<PosShiftDetail>($"{id}/handover", ct);

    internal Task<PosShiftDetail> SubmitShiftHandoverAsync(int id, PosShiftHandover input, CancellationToken ct) =>
        SaveShiftAsync<PosShiftDetail, PosShiftHandover>($"{id}/handover", input, ct);

    internal Task<PosShiftRow[]> GetShiftReviewQueueAsync(CancellationToken ct) =>
        GetShiftAsync<PosShiftRow[]>("reviews", ct);

    internal Task<PosShiftReviewDetail> GetShiftReviewAsync(int id, CancellationToken ct) =>
        GetShiftAsync<PosShiftReviewDetail>($"{id}/review", ct);

    internal Task<PosShiftReviewDetail> ReviewShiftAsync(int id, PosShiftReview input, CancellationToken ct) =>
        SaveShiftAsync<PosShiftReviewDetail, PosShiftReview>($"{id}/review", input, ct);

    internal Task<PosShiftReviewDetail> CloseShiftOnBehalfAsync(int id, PosShiftCloseOnBehalf input, CancellationToken ct) =>
        SaveShiftAsync<PosShiftReviewDetail, PosShiftCloseOnBehalf>($"{id}/close-on-behalf", input, ct);

    /// <summary>Ca làm mẫu và quầy bán do Quản lý tạo (Quản lý thấy cả mục đang tắt).</summary>
    internal Task<PosShiftOptions> GetShiftOptionsAsync(CancellationToken ct) =>
        GetShiftAsync<PosShiftOptions>("options", ct);

    internal async Task<PosShiftOptions> SaveShiftOptionsAsync(PosShiftOptions input, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync("api/internal/pos/shifts/options", input, ct);
        return await ReadPaymentAsync<PosShiftOptions>(response, ct);
    }

    private async Task<T> GetShiftAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/internal/pos/shifts/{path}", ct);
        return await ReadPaymentAsync<T>(response, ct);
    }

    private async Task<TResult> SaveShiftAsync<TResult, TInput>(string path, TInput input, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"api/internal/pos/shifts/{path}", input, ct);
        return await ReadPaymentAsync<TResult>(response, ct);
    }

    private static async Task<T> ReadPaymentAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            {
                var problem = await response.Content.ReadFromJsonAsync<PosSeatHoldProblem>(ct);
                if (problem?.Code is not null)
                    throw new PosPaymentApiException(problem.Code, problem.Detail ?? "Chưa xử lý được thanh toán.");
            }

            response.EnsureSuccessStatusCode();
        }

        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException("Missing POS payment response.");
    }

    private static string OrderPath(int orderId, string action) => $"api/internal/pos/orders/{orderId}/{action}";

    /// <summary>Không có suất chiếu là đơn chỉ bán bắp nước.</summary>
    private static string HoldPath(int? showtimeId, Guid draftKey) =>
        $"{(showtimeId is int id ? $"{ShowtimesPath}/{id}" : ConcessionsPath)}/holds/{draftKey:D}";
}

internal sealed class PosPaymentApiException(string code, string message,
    IReadOnlyList<ManagerUpcomingShowtime>? showtimes = null) : Exception(message)
{
    internal string Code { get; } = code;

    /// <summary>Các suất đang vướng, khi máy chủ chặn thao tác vì còn suất chiếu.</summary>
    internal IReadOnlyList<ManagerUpcomingShowtime>? Showtimes { get; } = showtimes;
}
