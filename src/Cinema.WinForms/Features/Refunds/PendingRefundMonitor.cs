using System.Text.Json;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Features.Refunds;

/// <summary>Đếm khoản hoàn chờ duyệt mỗi phút và khi được gọi. Lỗi mạng thì giữ số cũ; bị tắt quyền duyệt thì về 0.</summary>
internal sealed class PendingRefundMonitor : IDisposable
{
    private readonly InternalPosApiClient api;
    private readonly Action<int> changed;
    private readonly CancellationTokenSource lifetime = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 60_000 };
    private bool loading;
    private bool again;

    internal PendingRefundMonitor(InternalPosApiClient api, Action<int> changed)
    {
        this.api = api;
        this.changed = changed;
        timer.Tick += async (_, _) => await SessionHandler.InBackgroundAsync(RefreshAsync);
        timer.Start();
    }

    internal async Task RefreshAsync()
    {
        again = true;
        if (loading)
            return;
        loading = true;
        try
        {
            while (again && !lifetime.IsCancellationRequested)
            {
                again = false;
                int count = await api.GetPendingRefundCountAsync(lifetime.Token);
                if (!lifetime.IsCancellationRequested && !again)
                    changed(count);
            }
        }
        catch (PosPaymentApiException ex) when (ex.Code == "permission_denied")
        {
            if (!lifetime.IsCancellationRequested)
                changed(0);
        }
        catch (Exception ex) when (ex is HttpRequestException or PosPaymentApiException or JsonException or OperationCanceledException)
        {
        }
        finally
        {
            loading = false;
        }
    }

    public void Dispose()
    {
        timer.Dispose();
        lifetime.Cancel();
    }
}
