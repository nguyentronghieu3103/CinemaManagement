using System.Drawing;
using System.Windows.Forms;

namespace Cinema.WinForms.Controls;

/// <summary>Tiện ích giao diện dùng chung cho các màn hình Quản lý: báo lỗi nhập liệu, viền thẻ, ngày tháng, hộp thoại xác nhận.</summary>
internal static class FormUi
{
    /// <summary>Vai trò nội bộ: mã lưu trong CSDL và tên hiển thị.</summary>
    internal static readonly (string Code, string Label)[] Roles =
        [("Manager", "Quản lý"), ("Employee", "Nhân viên")];

    internal static string RoleLabel(string code) =>
        Roles.FirstOrDefault(r => r.Code == code).Label ?? (code == "Customer" ? "Khách hàng" : code);

    internal static string? RoleCode(string label) =>
        label == "Khách hàng" ? "Customer" : Roles.FirstOrDefault(r => r.Label == label).Code;

    internal static bool IsValidEmail(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    internal static bool IsValidPhone(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value.Trim(), @"^0[0-9]{9}$");

    internal static void SetError(Label errorLabel, string? message)
    {
        errorLabel.Text = message ?? "";
        errorLabel.Visible = !string.IsNullOrEmpty(message);
    }

    internal static string LocalTime(DateTimeOffset value) => value.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

    /// <summary>Gọi lại <paramref name="action"/> khi người dùng ngừng gõ một lúc (lọc tự động, không cần nút Lọc).</summary>
    internal static void OnTypingPaused(TextBox box, Func<Task> action, int delayMs = 400)
    {
        var timer = new System.Windows.Forms.Timer { Interval = delayMs };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            await action();
        };
        box.TextChanged += (_, _) =>
        {
            timer.Stop();
            timer.Start();
        };
        box.Disposed += (_, _) => timer.Dispose();
    }

    /// <summary>Nối nút con mắt với ô mật khẩu để hiện/ẩn ký tự đã nhập.</summary>
    internal static void WireReveal(TextBox box, CheckBox eye)
    {
        eye.CheckedChanged += (_, _) => box.UseSystemPasswordChar = !eye.Checked;
        new ToolTip().SetToolTip(eye, "Hiện / ẩn mật khẩu");
    }

    /// <summary>Vẽ viền cho các thẻ nền trắng (viền chỉ thấy khi chạy, không thấy trong cửa sổ Design).</summary>
    internal static void DrawBorders(params Panel[] cards)
    {
        foreach (var card in cards)
            card.Paint += UiTheme.DrawCardBorder;
    }

    /// <summary>Chọn sẵn mục đầu tiên của các ô danh sách ("Tất cả …").</summary>
    internal static void SelectFirst(params ComboBox[] boxes)
    {
        foreach (var box in boxes)
            box.SelectedIndex = 0;
    }

    internal static DateOnly? DateValue(DateTimePicker picker) =>
        picker.Checked ? DateOnly.FromDateTime(picker.Value.Date) : null;

    internal static void SetDate(DateTimePicker picker, DateOnly? value)
    {
        picker.Checked = value is not null;
        if (value is { } date)
            picker.Value = date.ToDateTime(TimeOnly.MinValue);
    }

    internal static bool Confirm(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "Xác nhận thao tác", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    internal static void Info(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
