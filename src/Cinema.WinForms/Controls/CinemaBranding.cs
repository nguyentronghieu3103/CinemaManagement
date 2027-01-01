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

    /// <summary>Thay logo mặc định bằng logo Quản lý đã tải lên, mỗi khi cửa sổ được mở hoặc quay lại.</summary>
    internal static void RefreshLogoOnActivation(Form form, PictureBox picture, Func<CancellationToken, Task<byte[]?>> getLogo)
    {
        bool loading = false;
        byte[]? shown = null;
        form.Activated += async (_, _) =>
        {
            if (loading)
                return;

            loading = true;
            try
            {
                byte[]? logo = await getLogo(CancellationToken.None);
                if (form.IsDisposed || logo is null || (shown is not null && logo.AsSpan().SequenceEqual(shown)))
                    return;

                using var stream = new MemoryStream(logo);
                using var source = Image.FromStream(stream);
                var old = picture.Image;
                picture.Image = new Bitmap(source);
                picture.SizeMode = PictureBoxSizeMode.Zoom;
                old?.Dispose();
                shown = logo;
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or ObjectDisposedException
                                           or ArgumentException)
            {
                // Giữ logo đang hiện khi máy chủ không phản hồi hoặc file ảnh hỏng.
            }
            finally
            {
                loading = false;
            }
        };
    }
}
