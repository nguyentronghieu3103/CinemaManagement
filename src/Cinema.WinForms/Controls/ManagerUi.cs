using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Controls;

/// <summary>Tiện ích dùng chung cho các màn hình Quản lý: định dạng tiền, gọi API an toàn, chống nháy khi vẽ.</summary>
internal static class ManagerUi
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    internal const string NoRefundReviewer =
        "Không còn Quản lý hoặc Admin nào khác đang hoạt động để duyệt khoản hoàn. " +
        "Hãy tạo hoặc mở khóa một tài khoản Quản lý (có quyền Duyệt hoàn tiền) để duyệt.";

    internal static string Money(decimal value) => value.ToString("#,##0", Vi) + " đ";

    internal static string Money(decimal? value) => value is { } amount ? Money(amount) : "—";

    internal static string Number(long value) => value.ToString("#,##0", Vi);

    internal static string Percent(double ratio) => (ratio * 100).ToString("0.0", Vi) + "%";

    internal static string Tier(string tier) => tier switch
    {
        "Silver" => "Bạc",
        "Gold" => "Vàng",
        "Diamond" => "Kim cương",
        _ => tier
    };

    internal static string SeatType(string type) => type switch
    {
        "Standard" => "Thường",
        "VIP" => "VIP",
        "Sweetbox" => "Đôi",
        _ => type
    };

    /// <summary>Ô lọc dạng danh sách chọn (không gõ tự do), chọn sẵn mục đầu tiên ("Tất cả …").</summary>
    internal static ComboBox FilterBox(int width, params string[] items)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, Font = UiTheme.Body };
        box.Items.AddRange(items);
        if (box.Items.Count > 0)
            box.SelectedIndex = 0;
        return box;
    }

    /// <summary>Bật DoubleBuffered cho Panel/Control (thuộc tính protected) để tránh nháy khi vẽ GDI+.</summary>
    internal static void EnableDoubleBuffer(Control control) =>
        typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(control, true);

    /// <summary>
    /// Chạy một thao tác gọi API: đổi con trỏ chờ, bắt lỗi mạng/nghiệp vụ và hiện thông báo.
    /// Trả về false nếu thất bại.
    /// </summary>
    internal static async Task<bool> RunAsync(Control owner, Func<Task> operation, string failure = "Không kết nối được máy chủ. Hãy thử lại.")
    {
        if (owner.IsDisposed)
            return false;
        var form = owner.FindForm();
        var cursor = form?.Cursor ?? Cursors.Default;
        if (form is not null)
            form.Cursor = Cursors.WaitCursor;
        try
        {
            await operation();
            return true;
        }
        catch (OperationCanceledException) when (owner.IsDisposed)
        {
            return false;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return false; // Người dùng đã chọn Đăng xuất ở cửa sổ hết phiên.
        }
        catch (PosPaymentApiException ex) when (ex.Showtimes is { Count: > 0 } showtimes)
        {
            if (!owner.IsDisposed)
            {
                using var modal = new ShowtimeListModal("Còn suất đang vướng", ex.Message, showtimes);
                modal.ShowDialog(form ?? owner);
            }
            return false;
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException
                                       or OperationCanceledException)
        {
            if (!owner.IsDisposed)
                MessageBox.Show(form ?? owner, ex is PosPaymentApiException problem ? problem.Message : failure,
                    "Thông báo", MessageBoxButtons.OK,
                    ex is PosPaymentApiException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
            return false;
        }
        finally
        {
            if (form is not null && !form.IsDisposed)
                form.Cursor = cursor;
        }
    }
}
