using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

/// <summary>Gọi API của role Quản lý. Dùng chung HttpClient (cookie đăng nhập) với InternalPosApiClient.</summary>
internal sealed class InternalManagerApiClient(HttpClient http)
{
    private const string Root = "api/internal/manager";

    // ---- Dashboard & báo cáo ----
    internal Task<ManagerDashboard> GetDashboardAsync(CancellationToken ct) =>
        GetAsync<ManagerDashboard>($"{Root}/reports/dashboard", ct);

    internal Task<ManagerReportSummary> GetReportSummaryAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        GetAsync<ManagerReportSummary>($"{Root}/reports/summary?fromDate={Date(from)}&toDate={Date(to)}", ct);

    internal Task<ManagerRevenueReport> GetRevenueReportAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        GetAsync<ManagerRevenueReport>($"{Root}/reports/export?fromDate={Date(from)}&toDate={Date(to)}", ct);

    // ---- Phim & phòng chiếu ----
    internal Task<ManagerMoviePage> GetMoviesAsync(string? status, string? search, int page, int size, CancellationToken ct) =>
        GetAsync<ManagerMoviePage>($"{Root}/movies?status={Escape(status)}&search={Escape(search)}&page={page}&size={size}", ct);

    internal Task<ManagerMovieRow> SetMovieStoppedAsync(int id, bool stopped, CancellationToken ct) =>
        SendAsync<ManagerMovieRow, ManagerMovieStopInput>(HttpMethod.Put, $"{Root}/movies/{id}/stopped",
            new ManagerMovieStopInput(stopped), ct);

    internal Task<ManagerUpcomingShowtime[]> GetUpcomingShowtimesAsync(int movieId, CancellationToken ct) =>
        GetAsync<ManagerUpcomingShowtime[]>($"{Root}/movies/{movieId}/showtimes", ct);

    internal Task<ManagerAuditoriumRow[]> GetAuditoriumsAsync(CancellationToken ct) =>
        GetAsync<ManagerAuditoriumRow[]>($"{Root}/auditoriums", ct);

    internal Task<ManagerSeatMap> GetSeatMapAsync(int auditoriumId, CancellationToken ct) =>
        GetAsync<ManagerSeatMap>($"{Root}/auditoriums/{auditoriumId}/seat-map", ct);

    internal Task<ManagerSeatMap> SaveSeatMapAsync(int auditoriumId, ManagerSeatMapInput input, CancellationToken ct) =>
        SendAsync<ManagerSeatMap, ManagerSeatMapInput>(HttpMethod.Put, $"{Root}/auditoriums/{auditoriumId}/seat-map", input, ct);

    internal Task<ManagerSeatLockImpact[]> GetSeatLockImpactAsync(int auditoriumId, ManagerSeatMapInput input, CancellationToken ct) =>
        SendAsync<ManagerSeatLockImpact[], ManagerSeatMapInput>(HttpMethod.Put, $"{Root}/auditoriums/{auditoriumId}/seat-map/impact", input, ct);

    /// <summary>Có Quản lý hoặc Admin khác đang hoạt động để duyệt khoản hoàn sắp tạo không.</summary>
    internal Task<bool> HasOtherRefundReviewerAsync(CancellationToken ct) =>
        GetAsync<bool>("api/internal/refund-reviewers/other", ct);

    // ---- Lịch chiếu & giá ----
    internal Task<ManagerShowtimeRow[]> GetShowtimesAsync(DateOnly date, CancellationToken ct) =>
        GetAsync<ManagerShowtimeRow[]>($"{Root}/showtimes?date={Date(date)}", ct);

    internal Task<ManagerShowtimeOptions> GetShowtimeOptionsAsync(CancellationToken ct) =>
        GetAsync<ManagerShowtimeOptions>($"{Root}/showtimes/options", ct);

    internal Task<ManagerShowtimeRow> CreateShowtimeAsync(ManagerShowtimeInput input, CancellationToken ct) =>
        SendAsync<ManagerShowtimeRow, ManagerShowtimeInput>(HttpMethod.Post, $"{Root}/showtimes", input, ct);

    internal Task<ManagerShowtimeRow> UpdateShowtimePricingAsync(int id, ManagerPricingInput input, CancellationToken ct) =>
        SendAsync<ManagerShowtimeRow, ManagerPricingInput>(HttpMethod.Put, $"{Root}/showtimes/{id}/pricing", input, ct);

    internal Task<ManagerShowtimeRow> UpdateShowtimeStatusAsync(int id, string status, CancellationToken ct,
        string? disruptionReason = null) =>
        SendAsync<ManagerShowtimeRow, ManagerShowtimeStatusInput>(HttpMethod.Put, $"{Root}/showtimes/{id}/status",
            new ManagerShowtimeStatusInput(status, disruptionReason), ct);

    // ---- Bắp nước & kho ----
    internal Task<ManagerProductRow[]> GetProductsAsync(string? supplier, CancellationToken ct) =>
        GetAsync<ManagerProductRow[]>($"{Root}/inventory/products?supplier={Escape(supplier)}", ct);

    internal Task<ManagerProductRow> CreateProductAsync(ManagerProductInput input, CancellationToken ct) =>
        SendAsync<ManagerProductRow, ManagerProductInput>(HttpMethod.Post, $"{Root}/inventory/products", input, ct);

    internal Task<ManagerProductRow> UpdateProductAsync(int id, ManagerProductInput input, CancellationToken ct) =>
        SendAsync<ManagerProductRow, ManagerProductInput>(HttpMethod.Put, $"{Root}/inventory/products/{id}", input, ct);

    internal Task<ManagerProductRow> SetProductSaleAsync(int id, ManagerProductSaleInput input, CancellationToken ct) =>
        SendAsync<ManagerProductRow, ManagerProductSaleInput>(HttpMethod.Put, $"{Root}/inventory/products/{id}/sale", input, ct);

    internal Task<ManagerProductRow> AdjustStockAsync(int id, ManagerStockAdjustInput input, CancellationToken ct) =>
        SendAsync<ManagerProductRow, ManagerStockAdjustInput>(HttpMethod.Put, $"{Root}/inventory/products/{id}/stock", input, ct);

    internal Task<ManagerProductRow> DeactivateProductAsync(int id, CancellationToken ct) =>
        SendAsync<ManagerProductRow, object?>(HttpMethod.Delete, $"{Root}/inventory/products/{id}", null, ct);

    internal Task<string[]> GetSuppliersAsync(CancellationToken ct) =>
        GetAsync<string[]>($"{Root}/inventory/suppliers", ct);

    internal Task<ManagerStockHistory> GetStockHistoryAsync(string? kind, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        GetAsync<ManagerStockHistory>($"{Root}/inventory/history?kind={Escape(kind)}&fromDate={from:yyyy-MM-dd}&toDate={to:yyyy-MM-dd}", ct);

    /// <summary>Các lần nhập của một món, mới nhất trước.</summary>
    internal Task<ManagerReceiptRow[]> GetProductReceiptsAsync(int productId, CancellationToken ct) =>
        GetAsync<ManagerReceiptRow[]>($"{Root}/inventory/receipts?take=100&productId={productId}", ct);

    internal Task<ManagerProductRow> CorrectReceiptAsync(int movementId, ManagerReceiptCorrectionInput input, CancellationToken ct) =>
        SendAsync<ManagerProductRow, ManagerReceiptCorrectionInput>(HttpMethod.Put, $"{Root}/inventory/receipts/{movementId}", input, ct);

    internal Task<ManagerConcessionTotals> GetConcessionTotalsAsync(CancellationToken ct) =>
        GetAsync<ManagerConcessionTotals>($"{Root}/inventory/totals", ct);

    internal Task<ManagerImportResult> ImportStockAsync(ManagerImportInput input, CancellationToken ct) =>
        SendAsync<ManagerImportResult, ManagerImportInput>(HttpMethod.Post, $"{Root}/inventory/import", input, ct);

    // ---- Thành viên & tích điểm ----
    internal Task<ManagerMemberPage> GetMembersAsync(string? search, string? tier, int page, int size, CancellationToken ct) =>
        GetAsync<ManagerMemberPage>($"{Root}/members?search={Escape(search)}&tier={Escape(tier)}&page={page}&size={size}", ct);

    internal Task<ManagerMemberDetail> GetMemberAsync(int id, CancellationToken ct) =>
        GetAsync<ManagerMemberDetail>($"{Root}/members/{id}", ct);

    internal Task<ManagerMemberRow> EditMemberAsync(int id, ManagerMemberEdit input, CancellationToken ct) =>
        SendAsync<ManagerMemberRow, ManagerMemberEdit>(HttpMethod.Put, $"{Root}/members/{id}", input, ct);

    internal Task<ManagerMemberRow> ReactivateMemberAsync(int id, CancellationToken ct) =>
        SendAsync<ManagerMemberRow, object?>(HttpMethod.Put, $"{Root}/members/{id}/reactivate", null, ct);

    internal Task<ManagerLoyaltyRules> GetLoyaltyRulesAsync(CancellationToken ct) =>
        GetAsync<ManagerLoyaltyRules>($"{Root}/members/loyalty-rules", ct);

    internal Task<ManagerRedeemResult> RedeemAsync(ManagerRedeemInput input, CancellationToken ct) =>
        SendAsync<ManagerRedeemResult, ManagerRedeemInput>(HttpMethod.Post, $"{Root}/members/redeem", input, ct);

    private async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        return await ReadAsync<T>(response, ct);
    }

    private async Task<TResult> SendAsync<TResult, TInput>(HttpMethod method, string path, TInput input, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (input is not null)
            request.Content = JsonContent.Create(input);
        using var response = await http.SendAsync(request, ct);
        return await ReadAsync<TResult>(response, ct);
    }

    /// <summary>Lỗi nghiệp vụ (ProblemDetails có "code") được ném thành PosPaymentApiException để màn hình hiện đúng thông báo.</summary>
    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            {
                var problem = await response.Content.ReadFromJsonAsync<PosSeatHoldProblem>(ct);
                if (problem?.Code is not null)
                    throw new PosPaymentApiException(problem.Code, problem.Detail ?? "Máy chủ từ chối yêu cầu.");
            }

            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new PosPaymentApiException("forbidden", "Tài khoản không có quyền Quản lý.");
            response.EnsureSuccessStatusCode();
        }

        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException("Missing manager API response.");
    }

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Escape(string? value) => Uri.EscapeDataString(value ?? string.Empty);
}
