using System.Net.Http.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

internal sealed class InternalAdminApiClient(HttpClient http)
{
    internal async Task<AdminAccountPage> GetAccountsAsync(CancellationToken ct) =>
        await http.GetFromJsonAsync<AdminAccountPage>("api/internal/admin/accounts?page=1&size=100", ct)
        ?? throw new InvalidOperationException("Không nhận được danh sách tài khoản.");
}
