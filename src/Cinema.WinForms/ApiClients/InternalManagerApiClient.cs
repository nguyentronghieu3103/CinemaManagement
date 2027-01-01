using System.Globalization;
using System.Net;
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

    // ---- Phim ----
    internal Task<ManagerMoviePage> GetMoviesAsync(string? status, string? licenseStatus, string? distributor, string? search,
        int page, int size, CancellationToken ct) =>
        GetAsync<ManagerMoviePage>($"{Root}/movies?status={Escape(status)}&licenseStatus={Escape(licenseStatus)}" +
            $"&distributor={Escape(distributor)}&search={Escape(search)}&page={page}&size={size}", ct);

    internal Task<ManagerMovieDetail> GetMovieAsync(int id, CancellationToken ct) =>
        GetAsync<ManagerMovieDetail>($"{Root}/movies/{id}", ct);

    internal Task<ManagerMovieDetail> CreateMovieAsync(ManagerMovieSaveInput input, CancellationToken ct) =>
        SendAsync<ManagerMovieDetail, ManagerMovieSaveInput>(HttpMethod.Post, $"{Root}/movies", input, ct);

    internal Task<ManagerMovieDetail> UpdateMovieAsync(int id, ManagerMovieSaveInput input, CancellationToken ct) =>
        SendAsync<ManagerMovieDetail, ManagerMovieSaveInput>(HttpMethod.Put, $"{Root}/movies/{id}", input, ct);

    internal Task DeleteMovieAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/movies/{id}", null, ct);

    internal Task<ManagerMovieRow> SetMovieStoppedAsync(int id, bool stopped, CancellationToken ct) =>
        SendAsync<ManagerMovieRow, ManagerMovieStopInput>(HttpMethod.Put, $"{Root}/movies/{id}/stopped",
            new ManagerMovieStopInput(stopped), ct);

    internal Task<ManagerUpcomingShowtime[]> GetUpcomingShowtimesAsync(int movieId, CancellationToken ct) =>
        GetAsync<ManagerUpcomingShowtime[]>($"{Root}/movies/{movieId}/showtimes", ct);

    // ---- Nhà phát hành ----
    internal Task<ManagerDistributorRow[]> GetDistributorsAsync(CancellationToken ct) =>
        GetAsync<ManagerDistributorRow[]>($"{Root}/distributors", ct);

    internal Task<ManagerDistributorRow> CreateDistributorAsync(ManagerDistributorInput input, CancellationToken ct) =>
        SendAsync<ManagerDistributorRow, ManagerDistributorInput>(HttpMethod.Post, $"{Root}/distributors", input, ct);

    internal Task<ManagerDistributorRow> UpdateDistributorAsync(int id, ManagerDistributorInput input, CancellationToken ct) =>
        SendAsync<ManagerDistributorRow, ManagerDistributorInput>(HttpMethod.Put, $"{Root}/distributors/{id}", input, ct);

    internal Task DeleteDistributorAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/distributors/{id}", null, ct);

    // ---- Phòng chiếu ----
    internal Task<ManagerAuditoriumRow[]> GetAuditoriumsAsync(CancellationToken ct) =>
        GetAsync<ManagerAuditoriumRow[]>($"{Root}/auditoriums", ct);

    internal async Task<string> GetNextAuditoriumCodeAsync(CancellationToken ct) =>
        (await GetAsync<NextCode>($"{Root}/auditoriums/next-code", ct)).Code;

    internal Task<ManagerAuditoriumRow> CreateAuditoriumAsync(ManagerAuditoriumInput input, CancellationToken ct) =>
        SendAsync<ManagerAuditoriumRow, ManagerAuditoriumInput>(HttpMethod.Post, $"{Root}/auditoriums", input, ct);

    internal Task<ManagerAuditoriumRow> UpdateAuditoriumAsync(int id, ManagerAuditoriumUpdateInput input, CancellationToken ct) =>
        SendAsync<ManagerAuditoriumRow, ManagerAuditoriumUpdateInput>(HttpMethod.Put, $"{Root}/auditoriums/{id}", input, ct);

    internal Task DeleteAuditoriumAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/auditoriums/{id}", null, ct);

    internal Task<ManagerSeatMap> GetSeatMapAsync(int auditoriumId, CancellationToken ct) =>
        GetAsync<ManagerSeatMap>($"{Root}/auditoriums/{auditoriumId}/seat-map", ct);

    internal Task<ManagerSeatMap> SaveSeatMapAsync(int auditoriumId, ManagerSeatMapInput input, CancellationToken ct) =>
        SendAsync<ManagerSeatMap, ManagerSeatMapInput>(HttpMethod.Put, $"{Root}/auditoriums/{auditoriumId}/seat-map", input, ct);

    internal Task<ManagerSeatLockImpact[]> GetSeatLockImpactAsync(int auditoriumId, ManagerSeatMapInput input, CancellationToken ct) =>
        SendAsync<ManagerSeatLockImpact[], ManagerSeatMapInput>(HttpMethod.Put, $"{Root}/auditoriums/{auditoriumId}/seat-map/impact", input, ct);

    /// <summary>Có Quản lý khác đang hoạt động để duyệt khoản hoàn sắp tạo không.</summary>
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

    // ---- Đối soát VNPAY ----
    internal Task<VnpayReviewItem[]> GetVnpayReviewsAsync(CancellationToken ct) =>
        GetAsync<VnpayReviewItem[]>($"{Root}/vnpay/reviews", ct);

    internal Task ResolveVnpayAsync(Guid id, VnpayReviewResolution input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Post, $"{Root}/vnpay/reviews/{id}/resolve", input, ct);

    // ---- Tài khoản ----
    internal Task<ManagerAccountPage> GetAccountsAsync(string? search, string? role, bool? active, int page, int size,
        CancellationToken ct)
    {
        var query = $"search={Escape(search)}&role={Escape(role)}&page={page}&size={size}";
        if (active is { } isActive)
            query += $"&active={(isActive ? "true" : "false")}";
        return GetAsync<ManagerAccountPage>($"{Root}/accounts?{query}", ct);
    }

    internal Task<ManagerAccountRow> CreateAccountAsync(ManagerAccountInput input, CancellationToken ct) =>
        SendAsync<ManagerAccountRow, ManagerAccountInput>(HttpMethod.Post, $"{Root}/accounts", input, ct);

    internal Task<ManagerAccountRow> UpdateAccountAsync(int id, ManagerAccountInput input, CancellationToken ct) =>
        SendAsync<ManagerAccountRow, ManagerAccountInput>(HttpMethod.Put, $"{Root}/accounts/{id}", input, ct);

    internal Task<ManagerAccountWork> GetAccountWorkAsync(int id, CancellationToken ct) =>
        GetAsync<ManagerAccountWork>($"{Root}/accounts/{id}/work", ct);

    internal Task<ManagerAccountRow> SetAccountStatusAsync(int id, bool isActive, CancellationToken ct) =>
        SendAsync<ManagerAccountRow, ManagerAccountStatusInput>(HttpMethod.Put, $"{Root}/accounts/{id}/status",
            new ManagerAccountStatusInput(isActive), ct);

    internal Task ResetPasswordAsync(int id, ManagerPasswordResetInput input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Post, $"{Root}/accounts/{id}/reset-password", input, ct);

    internal Task DeleteAccountAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/accounts/{id}", null, ct);

    // ---- Phân quyền Nhân viên ----
    internal Task<EmployeePermissions> GetEmployeePermissionsAsync(CancellationToken ct) =>
        GetAsync<EmployeePermissions>($"{Root}/employee-permissions", ct);

    internal Task ReplaceEmployeePermissionsAsync(EmployeePermissionsInput input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Put, $"{Root}/employee-permissions", input, ct);

    // ---- Cấu hình rạp & chính sách ----
    internal Task<ManagerCinemaSettings> GetSettingsAsync(CancellationToken ct) =>
        GetAsync<ManagerCinemaSettings>($"{Root}/settings", ct);

    internal Task<ManagerCinemaSettings> UpdateSettingsAsync(ManagerCinemaSettings input, CancellationToken ct) =>
        SendAsync<ManagerCinemaSettings, ManagerCinemaSettings>(HttpMethod.Put, $"{Root}/settings", input, ct);

    internal Task<ManagerUpcomingShowtime[]> GetShowtimesOutsideHoursAsync(CancellationToken ct) =>
        GetAsync<ManagerUpcomingShowtime[]>($"{Root}/settings/showtimes-outside-hours", ct);

    // ---- Nhật ký hoạt động & nhật ký lỗi ----
    internal Task<ManagerAuditPage> GetAuditAsync(string? action, DateOnly? from, DateOnly? to, string? user, int page, int size,
        CancellationToken ct) =>
        GetAsync<ManagerAuditPage>($"{Root}/logs/audit?action={Escape(action)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}" +
                                 $"&user={Escape(user)}&page={page}&size={size}", ct);

    internal Task<ManagerErrorLogPage> GetErrorLogsAsync(DateOnly? date, string? level, string? search, int take,
        CancellationToken ct)
    {
        string day = date is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
        return GetAsync<ManagerErrorLogPage>(
            $"{Root}/logs/errors?date={day}&level={Escape(level)}&search={Escape(search)}&take={take}", ct);
    }

    // ---- Logo rạp ----
    /// <summary>Logo hiện tại (null nếu chưa tải lên).</summary>
    internal Task<byte[]?> GetLogoAsync(CancellationToken ct) => CinemaLogoApi.GetAsync(http, ct);

    internal async Task UploadLogoAsync(byte[] bytes, string fileName, CancellationToken ct)
    {
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg");
        content.Add(file, "file", fileName);
        using var response = await http.PostAsync($"{Root}/settings/logo", content, ct);
        await EnsureSuccessAsync(response, ct);
    }

    private sealed record NextCode(string Code);

    private sealed record ApiProblem(string? Code, string? Detail, ManagerUpcomingShowtime[]? Showtimes);

    // ---- HTTP ----
    private async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        return await ReadAsync<T>(response, ct);
    }

    private async Task<TResult> SendAsync<TResult, TInput>(HttpMethod method, string path, TInput input, CancellationToken ct)
    {
        using var response = await SendAsync(method, path, input, ct);
        return await ReadAsync<TResult>(response, ct);
    }

    private async Task SendNoContentAsync<TInput>(HttpMethod method, string path, TInput input, CancellationToken ct)
    {
        using var response = await SendAsync(method, path, input, ct);
        await EnsureSuccessAsync(response, ct);
    }

    private async Task<HttpResponseMessage> SendAsync<TInput>(HttpMethod method, string path, TInput input, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (input is not null)
            request.Content = JsonContent.Create(input);
        return await http.SendAsync(request, ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException("Missing manager API response.");
    }

    /// <summary>Lỗi nghiệp vụ (ProblemDetails có "code") được ném thành PosPaymentApiException để màn hình hiện đúng thông báo.</summary>
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(ct);
            if (problem?.Code is not null)
                throw new PosPaymentApiException(problem.Code, problem.Detail ?? "Máy chủ từ chối yêu cầu.", problem.Showtimes);
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new PosPaymentApiException("forbidden", "Tài khoản không có quyền Quản lý.");
        response.EnsureSuccessStatusCode();
    }

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Escape(string? value) => Uri.EscapeDataString(value ?? string.Empty);
}
