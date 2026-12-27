using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

/// <summary>
/// Gọi API của role Admin (api/internal/admin). Dùng chung HttpClient (cookie đăng nhập) với InternalPosApiClient.
/// Lỗi nghiệp vụ (ProblemDetails có "code") được ném thành PosPaymentApiException để ManagerUi.RunAsync hiện đúng thông báo.
/// </summary>
internal sealed class InternalAdminApiClient(HttpClient http)
{
    private const string Root = "api/internal/admin";

    // ---- Tài khoản ----
    internal Task<AdminAccountPage> GetAccountsAsync(string? search, string? role, bool? active, int page, int size,
        CancellationToken ct)
    {
        var query = $"search={Escape(search)}&role={Escape(role)}&page={page}&size={size}";
        if (active is { } isActive)
            query += $"&active={(isActive ? "true" : "false")}";
        return GetAsync<AdminAccountPage>($"{Root}/accounts?{query}", ct);
    }

    internal Task<AdminAccountRow> CreateAccountAsync(AdminAccountInput input, CancellationToken ct) =>
        SendAsync<AdminAccountRow, AdminAccountInput>(HttpMethod.Post, $"{Root}/accounts", input, ct);

    internal Task<AdminAccountRow> UpdateAccountAsync(int id, AdminAccountInput input, CancellationToken ct) =>
        SendAsync<AdminAccountRow, AdminAccountInput>(HttpMethod.Put, $"{Root}/accounts/{id}", input, ct);

    internal Task<AdminAccountWork> GetAccountWorkAsync(int id, CancellationToken ct) =>
        GetAsync<AdminAccountWork>($"{Root}/accounts/{id}/work", ct);

    internal Task<AdminAccountRow> SetAccountStatusAsync(int id, bool isActive, CancellationToken ct) =>
        SendAsync<AdminAccountRow, AdminAccountStatusInput>(HttpMethod.Put, $"{Root}/accounts/{id}/status",
            new AdminAccountStatusInput(isActive), ct);

    internal Task ResetPasswordAsync(int id, AdminPasswordResetInput input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Post, $"{Root}/accounts/{id}/reset-password", input, ct);

    internal Task DeleteAccountAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/accounts/{id}", null, ct);

    // ---- Phân quyền ----
    internal Task<AdminPermissions> GetPermissionsAsync(string role, CancellationToken ct) =>
        GetAsync<AdminPermissions>($"{Root}/permissions/{Escape(role)}", ct);

    internal Task ReplacePermissionsAsync(string role, AdminPermissionsInput input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Put, $"{Root}/permissions/{Escape(role)}", input, ct);

    // ---- Cấu hình rạp & chính sách ----
    internal Task<AdminCinemaSettings> GetSettingsAsync(CancellationToken ct) =>
        GetAsync<AdminCinemaSettings>($"{Root}/settings", ct);

    internal Task<AdminCinemaSettings> UpdateSettingsAsync(AdminCinemaSettings input, CancellationToken ct) =>
        SendAsync<AdminCinemaSettings, AdminCinemaSettings>(HttpMethod.Put, $"{Root}/settings", input, ct);

    internal Task<ManagerUpcomingShowtime[]> GetShowtimesOutsideHoursAsync(CancellationToken ct) =>
        GetAsync<ManagerUpcomingShowtime[]>($"{Root}/settings/showtimes-outside-hours", ct);

    // ---- Nhật ký hoạt động ----
    internal Task<AdminAuditPage> GetAuditAsync(string? action, DateOnly? from, DateOnly? to, string? user, int page, int size,
        CancellationToken ct) =>
        GetAsync<AdminAuditPage>($"{Root}/audit?action={Escape(action)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}" +
                                 $"&user={Escape(user)}&page={page}&size={size}", ct);

    // ---- Danh mục phim & cấp phép ----
    internal Task<AdminMoviePage> GetMoviesAsync(string? search, string? licenseStatus, string? distributor, int page,
        int size, CancellationToken ct) =>
        GetAsync<AdminMoviePage>($"{Root}/movies?search={Escape(search)}&licenseStatus={Escape(licenseStatus)}" +
                                 $"&distributor={Escape(distributor)}&page={page}&size={size}", ct);

    internal Task<AdminMovieDetail> GetMovieAsync(int id, CancellationToken ct) =>
        GetAsync<AdminMovieDetail>($"{Root}/movies/{id}", ct);

    internal Task<AdminMovieDetail> CreateMovieAsync(AdminMovieSaveInput input, CancellationToken ct) =>
        SendAsync<AdminMovieDetail, AdminMovieSaveInput>(HttpMethod.Post, $"{Root}/movies", input, ct);

    internal Task<AdminMovieDetail> UpdateMovieAsync(int id, AdminMovieSaveInput input, CancellationToken ct) =>
        SendAsync<AdminMovieDetail, AdminMovieSaveInput>(HttpMethod.Put, $"{Root}/movies/{id}", input, ct);

    internal Task DeleteMovieAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/movies/{id}", null, ct);

    // ---- Nhà phát hành ----
    internal Task<AdminDistributorRow[]> GetDistributorsAsync(CancellationToken ct) =>
        GetAsync<AdminDistributorRow[]>($"{Root}/distributors", ct);

    internal Task<AdminDistributorRow> CreateDistributorAsync(AdminDistributorInput input, CancellationToken ct) =>
        SendAsync<AdminDistributorRow, AdminDistributorInput>(HttpMethod.Post, $"{Root}/distributors", input, ct);

    internal Task<AdminDistributorRow> UpdateDistributorAsync(int id, AdminDistributorInput input, CancellationToken ct) =>
        SendAsync<AdminDistributorRow, AdminDistributorInput>(HttpMethod.Put, $"{Root}/distributors/{id}", input, ct);

    internal Task DeleteDistributorAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/distributors/{id}", null, ct);

    // ---- Phòng chiếu ----
    internal Task<ManagerAuditoriumRow[]> GetAuditoriumsAsync(CancellationToken ct) =>
        GetAsync<ManagerAuditoriumRow[]>($"{Root}/auditoriums", ct);

    internal async Task<string> GetNextAuditoriumCodeAsync(CancellationToken ct) =>
        (await GetAsync<NextCode>($"{Root}/auditoriums/next-code", ct)).Code;

    internal Task<ManagerAuditoriumRow> CreateAuditoriumAsync(AdminAuditoriumInput input, CancellationToken ct) =>
        SendAsync<ManagerAuditoriumRow, AdminAuditoriumInput>(HttpMethod.Post, $"{Root}/auditoriums", input, ct);

    internal Task<ManagerAuditoriumRow> UpdateAuditoriumAsync(int id, AdminAuditoriumUpdateInput input, CancellationToken ct) =>
        SendAsync<ManagerAuditoriumRow, AdminAuditoriumUpdateInput>(HttpMethod.Put, $"{Root}/auditoriums/{id}", input, ct);

    internal Task DeleteAuditoriumAsync(int id, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/auditoriums/{id}", null, ct);

    // ---- Hệ thống & nhật ký lỗi ----
    internal Task<AdminSystemStatus> GetSystemStatusAsync(CancellationToken ct) =>
        GetAsync<AdminSystemStatus>($"{Root}/system/status", ct);

    internal Task<VnpayReviewItem[]> GetVnpayReviewsAsync(CancellationToken ct) =>
        GetAsync<VnpayReviewItem[]>($"{Root}/vnpay/reviews", ct);

    internal Task ResolveVnpayAsync(Guid id, VnpayReviewResolution input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Post, $"{Root}/vnpay/reviews/{id}/resolve", input, ct);

    internal Task<LegacyWebPaymentReview[]> GetLegacyWebPaymentsAsync(CancellationToken ct) =>
        GetAsync<LegacyWebPaymentReview[]>($"{Root}/legacy-web-payments", ct);

    internal Task ResolveLegacyWebPaymentAsync(int id, LegacyWebPaymentResolution input, CancellationToken ct) =>
        SendNoContentAsync(HttpMethod.Post, $"{Root}/legacy-web-payments/{id}/resolve", input, ct);

    internal Task<AdminErrorLogPage> GetErrorLogsAsync(DateOnly? date, string? level, string? search, int take,
        CancellationToken ct)
    {
        string day = date is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
        return GetAsync<AdminErrorLogPage>(
            $"{Root}/error-logs?date={day}&level={Escape(level)}&search={Escape(search)}&take={take}", ct);
    }

    // ---- Bảo trì dữ liệu ----
    internal Task<AdminIntegrityReport> GetIntegrityAsync(CancellationToken ct) =>
        GetAsync<AdminIntegrityReport>($"{Root}/maintenance/integrity", ct);

    internal Task<AdminIntegrityDetails> GetIntegrityDetailsAsync(string key, CancellationToken ct) =>
        GetAsync<AdminIntegrityDetails>($"{Root}/maintenance/integrity/{Escape(key)}", ct);

    internal Task<AdminMissingRefundResult> CreateMissingRefundsAsync(CancellationToken ct) =>
        SendAsync<AdminMissingRefundResult, object?>(HttpMethod.Post, $"{Root}/maintenance/missing-refunds", null, ct);

    /// <summary>Có Quản lý hoặc Admin khác đang hoạt động để duyệt khoản hoàn sắp tạo không.</summary>
    internal Task<bool> HasOtherRefundReviewerAsync(CancellationToken ct) =>
        GetAsync<bool>("api/internal/refund-reviewers/other", ct);

    internal Task<AdminCleanupResult> CleanupAsync(string password, CancellationToken ct) =>
        SendAsync<AdminCleanupResult, AdminReauthInput>(HttpMethod.Post, $"{Root}/maintenance/cleanup",
            new AdminReauthInput(password), ct);

    // ---- Sao lưu & phục hồi ----
    /// <summary>Dữ liệu lớn có thể cần vài phút để sao lưu hoặc phục hồi.</summary>
    private static readonly TimeSpan BackupTimeout = TimeSpan.FromMinutes(10);

    internal Task<AdminRestoreCheck> GetRestoreCheckAsync(CancellationToken ct) =>
        GetAsync<AdminRestoreCheck>($"{Root}/backups/restore-check", ct);

    internal Task<AdminBackupOverview> GetBackupsAsync(CancellationToken ct) =>
        GetAsync<AdminBackupOverview>($"{Root}/backups", ct);

    internal Task<AdminBackupRow> BackupAsync(CancellationToken ct) =>
        SendAsync<AdminBackupRow, object?>(HttpMethod.Post, $"{Root}/backups", null, ct, BackupTimeout);

    internal Task<AdminRestoreResult> RestoreAsync(int backupId, AdminRestoreInput input, CancellationToken ct) =>
        SendAsync<AdminRestoreResult, AdminRestoreInput>(HttpMethod.Post, $"{Root}/backups/{backupId}/restore", input, ct, BackupTimeout);

    internal Task DeleteBackupFileAsync(int backupId, CancellationToken ct) =>
        SendNoContentAsync<object?>(HttpMethod.Delete, $"{Root}/backups/{backupId}", null, ct);

    // ---- Logo rạp ----
    /// <summary>Logo hiện tại (null nếu chưa tải lên). Mọi tài khoản nội bộ đều đọc được.</summary>
    internal async Task<byte[]?> GetLogoAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("api/internal/branding/logo", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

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

    private sealed record AdminProblem(string? Code, string? Detail, ManagerUpcomingShowtime[]? Showtimes);

    // ---- HTTP ----
    private async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException("Missing admin API response.");
    }

    private async Task<TResult> SendAsync<TResult, TInput>(HttpMethod method, string path, TInput input,
        CancellationToken ct, TimeSpan? timeout = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (timeout is { } longer)
            request.Options.Set(SessionHandler.TimeoutOption, longer);
        if (input is not null)
            request.Content = JsonContent.Create(input);
        using var response = await http.SendAsync(request, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<TResult>(ct) ?? throw new JsonException("Missing admin API response.");
    }

    private async Task SendNoContentAsync<TInput>(HttpMethod method, string path, TInput input, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (input is not null)
            request.Content = JsonContent.Create(input);
        using var response = await http.SendAsync(request, ct);
        await EnsureSuccessAsync(response, ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<AdminProblem>(ct);
            if (problem?.Code is not null)
                throw new PosPaymentApiException(problem.Code, problem.Detail ?? "Máy chủ từ chối yêu cầu.", problem.Showtimes);
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new PosPaymentApiException("forbidden", "Tài khoản không có quyền Admin.");
        response.EnsureSuccessStatusCode();
    }

    private static string Escape(string? value) => Uri.EscapeDataString(value ?? string.Empty);
}
