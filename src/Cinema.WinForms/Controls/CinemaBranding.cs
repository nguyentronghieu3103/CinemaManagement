using System.Text.Json;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Controls;

internal static class CinemaBranding
{
    internal static void RefreshNameOnActivation(Form form, Label label, string titleSuffix, InternalPosApiClient api)
    {
        label.UseMnemonic = false;
        label.AutoEllipsis = true;
        bool loading = false;
        form.Activated += async (_, _) =>
        {
            if (loading)
                return;

            loading = true;
            try
            {
                string? name = await api.GetCinemaNameAsync(CancellationToken.None);
                if (!form.IsDisposed && !string.IsNullOrWhiteSpace(name))
                {
                    label.Text = name.ToUpperInvariant();
                    form.Text = $"{name} · {titleSuffix}";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException
                                           or ObjectDisposedException)
            {
                // Tiếp tục hiển thị tên hiện tại khi máy chủ không phản hồi.
            }
            finally
            {
                loading = false;
            }
        };
    }
}
