using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Tiện ích giao diện dùng chung cho các màn hình Admin: khung trang, thẻ, lưới nhập liệu, hộp thoại xác nhận.</summary>
internal static class AdminUi
{
    /// <summary>Vai trò nội bộ: mã lưu trong CSDL và tên hiển thị.</summary>
    internal static readonly (string Code, string Label)[] Roles =
        [("Admin", "Admin"), ("Manager", "Quản lý"), ("Employee", "Nhân viên")];

    internal static string RoleLabel(string code) =>
        Roles.FirstOrDefault(r => r.Code == code).Label ?? (code == "Customer" ? "Khách hàng" : code);

    internal static string? RoleCode(string label) =>
        label == "Khách hàng" ? "Customer" : Roles.FirstOrDefault(r => r.Label == label).Code;

    internal static bool IsValidEmail(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    internal static bool IsValidPhone(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value.Trim(), @"^0[0-9]{9}$");

    internal static Label ErrorLabel() => new()
    {
        AutoSize = true,
        ForeColor = UiTheme.Danger,
        Font = UiTheme.Small,
        Margin = new Padding(0, 0, 0, 4),
        Visible = false,
        UseMnemonic = false
    };

    internal static void SetError(Label errorLabel, string? message)
    {
        errorLabel.Text = message ?? "";
        errorLabel.Visible = !string.IsNullOrEmpty(message);
    }

    internal static Label AddFieldWithError(TableLayoutPanel table, string label, Control input)
    {
        AddField(table, label, input);
        var err = ErrorLabel();
        table.Controls.Add(err);
        return err;
    }

    internal static string LocalTime(DateTimeOffset value) => value.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

    /// <summary>Thẻ nền trắng có viền, có tiêu đề nhỏ in hoa ở trên.</summary>
    internal static Panel Card(string? title = null, DockStyle dock = DockStyle.Fill, int size = 0)
    {
        var card = new Panel { BackColor = UiTheme.CardBg, Dock = dock, Padding = new Padding(18, title is null ? 16 : 50, 18, 16) };
        if (dock is DockStyle.Left or DockStyle.Right) card.Width = size;
        if (dock is DockStyle.Top or DockStyle.Bottom) card.Height = size;
        card.Paint += UiTheme.DrawCardBorder;
        if (title is not null)
            card.Controls.Add(new Label
            {
                Text = title.ToUpperInvariant(), Font = UiTheme.H3, ForeColor = UiTheme.TextMain,
                AutoSize = true, Location = new Point(18, 18), UseMnemonic = false
            });
        return card;
    }

    /// <summary>Thanh kéo giữa danh sách và thẻ chi tiết bên phải: kéo sang trái để mở rộng thẻ chi tiết.</summary>
    internal static Splitter Splitter() => new()
    {
        Dock = DockStyle.Right, Width = 12, BackColor = UiTheme.MainBg, MinSize = 300, MinExtra = 360, Cursor = Cursors.VSplit
    };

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

    /// <summary>Ô mật khẩu kèm nút con mắt để hiện/ẩn ký tự đã nhập.</summary>
    internal static Panel WithReveal(TextBox box)
    {
        box.UseSystemPasswordChar = true;
        box.Dock = DockStyle.Fill;
        var host = new Panel { Height = box.PreferredHeight + 2, BackColor = Color.Transparent };
        var eye = new CheckBox
        {
            Appearance = Appearance.Button, Text = "👁", Dock = DockStyle.Right, Width = 36, FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, TabStop = false, BackColor = UiTheme.CardBg
        };
        eye.FlatAppearance.BorderColor = UiTheme.Border;
        eye.FlatAppearance.CheckedBackColor = ColorTranslator.FromHtml("#DBEAFE");
        eye.CheckedChanged += (_, _) => box.UseSystemPasswordChar = !eye.Checked;
        new ToolTip().SetToolTip(eye, "Hiện / ẩn mật khẩu");
        host.Controls.Add(box);
        host.Controls.Add(eye);
        return host;
    }

    /// <summary>Khoảng trống giữa các thẻ khi dùng Dock.</summary>
    internal static Panel Gap(DockStyle dock, int size = 16) => new()
    {
        Dock = dock, Width = size, Height = size, BackColor = Color.Transparent
    };

    /// <summary>Hàng công cụ (ô tìm kiếm, bộ lọc, nút) xếp ngang từ trái sang phải.</summary>
    internal static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Top, Height = 48, WrapContents = false, FlowDirection = FlowDirection.LeftToRight,
        Padding = new Padding(0, 0, 0, 8), BackColor = Color.Transparent
    };

    /// <summary>Lưới nhãn – ô nhập theo 1 cột (nhãn trên, ô dưới), hợp với thẻ chi tiết bên phải.</summary>
    internal static TableLayoutPanel FieldStack()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1,
            BackColor = Color.Transparent
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return table;
    }

    internal static Label AddField(TableLayoutPanel table, string label, Control input)
    {
        var caption = new Label
        {
            Text = label, AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small,
            Margin = new Padding(0, 8, 0, 2), UseMnemonic = false
        };
        table.Controls.Add(caption);
        input.Dock = DockStyle.Top;
        input.Margin = new Padding(0, 0, 0, 2);
        table.Controls.Add(input);
        return caption;
    }

    /// <summary>
    /// Vùng cuộn dọc trong thẻ chi tiết dài (Dock Fill vào <paramref name="host"/>) chứa một FieldStack.
    /// FieldStack bám mép trên để lấp đầy chiều ngang và tự tính chiều cao theo nội dung.
    /// </summary>
    internal static TableLayoutPanel ScrollStack(Control host)
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
        var stack = FieldStack();
        scroll.Controls.Add(stack);
        host.Controls.Add(scroll);
        scroll.BringToFront();
        return stack;
    }

    internal static Label Section(string text) => new()
    {
        Text = text.ToUpperInvariant(), AutoSize = true, Font = UiTheme.H3, ForeColor = UiTheme.TextMain,
        Margin = new Padding(0, 18, 0, 2), UseMnemonic = false
    };

    /// <summary>Thêm nút chiếm hết bề ngang vào FieldStack.</summary>
    internal static void AddButton(TableLayoutPanel stack, Button button, int topMargin = 10)
    {
        button.Dock = DockStyle.Top;
        button.Height = 38;
        button.Margin = new Padding(0, topMargin, 0, 0);
        stack.Controls.Add(button);
    }

    /// <summary>Lưới 2 cột (nhãn trái, ô phải), hợp với màn hình cấu hình.</summary>
    internal static TableLayoutPanel FieldGrid()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2,
            BackColor = Color.Transparent
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return table;
    }

    internal static void AddRow(TableLayoutPanel table, string label, Control input, string? hint = null)
    {
        table.Controls.Add(new Label
        {
            Text = label, AutoSize = true, ForeColor = UiTheme.TextMain, Font = UiTheme.Body,
            Margin = new Padding(0, 10, 12, 4), UseMnemonic = false
        });
        input.Margin = new Padding(0, 6, 0, 4);
        input.Width = input is NumericUpDown or DateTimePicker ? 140 : 360;
        if (hint is null)
        {
            table.Controls.Add(input);
            return;
        }

        var cell = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, BackColor = Color.Transparent };
        cell.Controls.Add(input);
        cell.Controls.Add(new Label { Text = hint, AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Margin = new Padding(8, 10, 0, 0) });
        table.Controls.Add(cell);
    }

    internal static TextBox Text(string placeholder = "", int maxLength = 250) =>
        new() { PlaceholderText = placeholder, MaxLength = maxLength, Font = UiTheme.Body };

    internal static NumericUpDown Number(decimal min, decimal max, decimal increment = 1) =>
        new() { Minimum = min, Maximum = max, Increment = increment, ThousandsSeparator = true, Font = UiTheme.Body, TextAlign = HorizontalAlignment.Right };

    internal static DateTimePicker TimePicker() =>
        new() { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Font = UiTheme.Body };

    internal static Button Sized(Button button, int width)
    {
        button.Width = width;
        button.Margin = new Padding(0, 0, 8, 0);
        return button;
    }

    /// <summary>Nút lưu màu xanh lá chiếm hết bề ngang thẻ, giống mockup ("LƯU THAY ĐỔI (F2)").</summary>
    internal static Button SaveButton(string text = "LƯU THAY ĐỔI (F2)")
    {
        var button = UiTheme.SuccessButton(text);
        button.Dock = DockStyle.Bottom;
        button.Height = 42;
        return button;
    }

    /// <summary>Dải cảnh báo màu vàng (thao tác nguy hiểm, cấu hình còn thiếu…).</summary>
    internal static Label WarningBanner(string text) => new()
    {
        Text = "⚠ " + text, Dock = DockStyle.Top, Height = 38, Padding = new Padding(12, 0, 12, 0),
        TextAlign = ContentAlignment.MiddleLeft, BackColor = ColorTranslator.FromHtml("#FEF3C7"),
        ForeColor = ColorTranslator.FromHtml("#92400E"), Font = UiTheme.Body
    };

    internal static Label Note(string text) => new()
    {
        Text = text, Dock = DockStyle.Top, AutoSize = false, Height = 54, Padding = new Padding(10, 6, 10, 6),
        BackColor = ColorTranslator.FromHtml("#EFF6FF"), ForeColor = ColorTranslator.FromHtml("#1E40AF"), Font = UiTheme.Small
    };

    /// <summary>
    /// Hỏi lại mật khẩu của chính Admin cho thao tác nhạy cảm (back-end kiểm tra lại). Trả về null nếu bấm Hủy.
    /// </summary>
    internal static string? AskPassword(IWin32Window? owner, string operation)
    {
        using var dialog = new Form
        {
            Text = "Xác nhận thao tác nhạy cảm", StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(430, 190),
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
            BackColor = UiTheme.CardBg, Font = UiTheme.Body
        };
        var message = new Label
        {
            Text = operation + "\nNhập lại mật khẩu của bạn để xác nhận.", Location = new Point(22, 18),
            Size = new Size(386, 58), ForeColor = UiTheme.TextMain, UseMnemonic = false
        };
        var password = new TextBox { PlaceholderText = "Mật khẩu hiện tại" };
        var passwordHost = WithReveal(password);
        passwordHost.SetBounds(22, 84, 386, passwordHost.Height);
        var cancel = UiTheme.SecondaryButton("Hủy");
        cancel.SetBounds(222, 134, 90, 36);
        cancel.DialogResult = DialogResult.Cancel;
        var confirm = UiTheme.DangerOutlineButton("Xác nhận");
        confirm.SetBounds(318, 134, 90, 36);
        confirm.DialogResult = DialogResult.OK;
        dialog.Controls.AddRange([message, passwordHost, cancel, confirm]);
        dialog.AcceptButton = confirm;
        dialog.CancelButton = cancel;
        return dialog.ShowDialog(owner) == DialogResult.OK && password.Text.Length > 0 ? password.Text : null;
    }

    /// <summary>DateTimePicker có ô tick: bỏ tick = không có ngày (null).</summary>
    internal static DateTimePicker OptionalDate() =>
        new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", ShowCheckBox = true, Checked = false, Font = UiTheme.Body };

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

    /// <summary>Ô lưới có sẵn style chung, đổ đầy phần còn lại của thẻ.</summary>
    internal static DataGridView Grid(params (string Name, string Header, int FillWeight)[] columns)
    {
        var grid = UiTheme.Grid();
        grid.Dock = DockStyle.Fill;
        foreach (var (name, header, weight) in columns)
        {
            var index = grid.Columns.Add(name, header);
            grid.Columns[index].FillWeight = weight;
        }
        return grid;
    }
}
