using System.Net;
using System.Text.Json;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Forms;

internal sealed class PasswordResetDialogRequest
{
    private readonly Form dialog;
    private readonly Label message;
    private readonly Control[] controls;
    private CancellationTokenSource? pendingRequest;

    public PasswordResetDialogRequest(Form dialog, Label message, params Control[] controls)
    {
        this.dialog = dialog;
        this.message = message;
        this.controls = controls;
        dialog.FormClosed += (_, _) => pendingRequest?.Cancel();
    }

    public async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (pendingRequest is not null)
            return;

        using var cancellation = new CancellationTokenSource();
        pendingRequest = cancellation;
        SetBusy(true);
        ShowStatus("Đang xử lý…");

        try
        {
            await action(cancellation.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            if (!cancellation.IsCancellationRequested)
                ShowError("Không thể kết nối với máy chủ. Vui lòng thử lại.");
        }
        finally
        {
            pendingRequest = null;
            if (!dialog.IsDisposed)
                SetBusy(false);
        }
    }

    public void ShowStatus(string text) => SetMessage(text, UiTheme.TextMuted);

    public void ShowError(string text) => SetMessage(text, UiTheme.Danger);

    public void ShowError(HttpStatusCode status, string fallback) => ShowError(status switch
    {
        HttpStatusCode.TooManyRequests => "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau.",
        HttpStatusCode.ServiceUnavailable => "Máy chủ chưa sẵn sàng gửi mã. Vui lòng thử lại sau.",
        _ => fallback
    });

    private void SetMessage(string text, Color color)
    {
        message.ForeColor = color;
        message.Text = text;
    }

    private void SetBusy(bool busy)
    {
        foreach (var control in controls)
            control.Enabled = !busy;
    }
}
