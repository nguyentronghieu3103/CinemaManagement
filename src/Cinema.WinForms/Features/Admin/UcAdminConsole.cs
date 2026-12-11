using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Admin;

/// <summary>Frontend contract for administration features. It does not access data or APIs.</summary>
public sealed class UcAdminConsole : UserControl
{
    private const string PendingApi = "Giao diện đã sẵn sàng, nhưng chưa có API quản trị nên dữ liệu chưa được thay đổi.";

    public UcAdminConsole()
    {
        BackColor = UiTheme.MainBg;
        Dock = DockStyle.Fill;
        var header = new Panel { Dock = DockStyle.Top, Height = 86 };
        header.Controls.Add(new Label { Text = "Quản trị hệ thống", Font = UiTheme.H1, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new Point(28, 15) });
        header.Controls.Add(new Label { Text = "Tài khoản, phân quyền, cấu hình, nhật ký và cơ sở dữ liệu", Font = UiTheme.Body, ForeColor = UiTheme.TextMuted, AutoSize = true, Location = new Point(29, 51) });
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 8) };
        UiTheme.StyleTab(tabs);
        tabs.TabPages.Add(Accounts());
        tabs.TabPages.Add(Permissions());
        tabs.TabPages.Add(Settings());
        tabs.TabPages.Add(Monitoring());
        tabs.TabPages.Add(Database());
        Controls.Add(tabs);
        Controls.Add(header);
    }

    private TabPage Accounts()
    {
        var tab = Page("Tài khoản"); var card = Card();
        var search = new TextBox { PlaceholderText = "Tìm theo tên, tài khoản hoặc email", Width = 260, Location = new Point(22, 25) };
        var role = Combo(new[] { "Tất cả vai trò", "Admin", "Quản lý", "Nhân viên" }, 293, 24, 155);
        var state = Combo(new[] { "Tất cả trạng thái", "Đang hoạt động", "Đã khóa" }, 458, 24, 160);
        var find = UiTheme.SecondaryButton("Tìm kiếm"); find.SetBounds(628, 20, 105, 36); find.Click += (_, _) => Pending();
        var add = UiTheme.PrimaryButton("+ Thêm tài khoản"); add.SetBounds(748, 20, 162, 36); add.Click += (_, _) => Pending();
        var grid = Grid(new[] { "Tên đăng nhập", "Họ tên", "Vai trò", "Email", "Trạng thái" }, 76, 260);
        var edit = UiTheme.SecondaryButton("Sửa"); edit.SetBounds(22, 354, 90, 36); edit.Click += (_, _) => Pending();
        var block = UiTheme.DangerOutlineButton("Khóa / mở khóa"); block.SetBounds(122, 354, 132, 36); block.Click += (_, _) => ConfirmSensitive("Khóa / mở khóa tài khoản");
        var reset = UiTheme.SecondaryButton("Đặt lại mật khẩu"); reset.SetBounds(264, 354, 145, 36); reset.Click += (_, _) => ConfirmSensitive("Đặt lại mật khẩu");
        card.Controls.AddRange([search, role, state, find, add, grid, edit, block, reset]); tab.Controls.Add(card); return tab;
    }

    private TabPage Permissions()
    {
        var tab = Page("Phân quyền"); var card = Card();
        card.Controls.Add(new Label { Text = "Vai trò và quyền truy cập", Font = UiTheme.H2, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new Point(22, 20) });
        var roles = Combo(new[] { "Admin", "Quản lý", "Nhân viên" }, 22, 56, 190);
        var save = UiTheme.PrimaryButton("Lưu phân quyền"); save.SetBounds(744, 54, 166, 36); save.Click += (_, _) => Pending();
        var grid = UiTheme.Grid(); grid.SetBounds(22, 108, 888, 254);
        foreach (var c in new[] { "Chức năng", "Xem", "Thêm", "Sửa", "Xóa" }) grid.Columns.Add(c, c);
        foreach (var item in new[] { "Quản lý tài khoản", "Cấu hình rạp", "Nhật ký hoạt động", "Sao lưu & phục hồi" }) grid.Rows.Add(item, "☐", "☐", "☐", "☐");
        card.Controls.AddRange([roles, save, grid]); tab.Controls.Add(card); return tab;
    }

    private TabPage Settings()
    {
        var tab = Page("Cấu hình"); var tabs = new TabControl { Dock = DockStyle.Fill }; UiTheme.StyleTab(tabs);
        tabs.TabPages.Add(FormPage("Rạp", new[] { "Tên rạp", "Địa chỉ", "Hotline in trên vé", "Giờ mở cửa", "Giờ đóng cửa" }));
        tabs.TabPages.Add(FormPage("Chính sách", new[] { "Thời hạn hoàn vé", "Phí hoàn vé", "Hạn hoàn tiền", "Thời gian giữ ghế", "Mở check-in sớm", "Ngừng bán vé" }));
        tabs.TabPages.Add(FormPage("Hệ thống & API", new[] { "Connection string", "API Chatbot AI", "Dịch vụ gửi mail vé", "API thời tiết" }));
        tab.Controls.Add(tabs); return tab;
    }

    private TabPage Monitoring()
    {
        var tab = Page("Giám sát"); var tabs = new TabControl { Dock = DockStyle.Fill }; UiTheme.StyleTab(tabs);
        tabs.TabPages.Add(LogPage("Nhật ký lỗi", new[] { "Thời gian", "Mức độ", "Nguồn", "Nội dung lỗi" }));
        tabs.TabPages.Add(LogPage("Nhật ký hoạt động", new[] { "Thời gian", "Người dùng", "Hành động", "Đối tượng", "Chi tiết" }));
        tab.Controls.Add(tabs); return tab;
    }

    private TabPage Database()
    {
        var tab = Page("Cơ sở dữ liệu"); var card = Card();
        card.Controls.Add(new Label { Text = "Sao lưu & phục hồi", Font = UiTheme.H2, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new Point(22, 20) });
        var backup = UiTheme.PrimaryButton("Tạo bản sao lưu (.bak)"); backup.SetBounds(22, 55, 190, 36); backup.Click += (_, _) => Pending();
        var script = UiTheme.SecondaryButton("Xuất script SQL"); script.SetBounds(222, 55, 145, 36); script.Click += (_, _) => Pending();
        var restore = UiTheme.DangerOutlineButton("Phục hồi CSDL"); restore.SetBounds(377, 55, 135, 36); restore.Click += (_, _) => ConfirmSensitive("Phục hồi cơ sở dữ liệu");
        var grid = Grid(new[] { "Tệp sao lưu", "Thời gian", "Dung lượng", "Định dạng" }, 112, 150);
        card.Controls.Add(new Label { Text = "Bảo trì dữ liệu", Font = UiTheme.H2, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new Point(22, 292) });
        var integrity = UiTheme.SecondaryButton("Kiểm tra toàn vẹn dữ liệu"); integrity.SetBounds(22, 326, 205, 36); integrity.Click += (_, _) => Pending();
        var cleanup = UiTheme.DangerOutlineButton("Dọn dẹp dữ liệu rác"); cleanup.SetBounds(237, 326, 185, 36); cleanup.Click += (_, _) => ConfirmSensitive("Dọn dẹp dữ liệu rác");
        card.Controls.AddRange([backup, script, restore, grid, integrity, cleanup]); tab.Controls.Add(card); return tab;
    }

    private TabPage FormPage(string name, IEnumerable<string> fields)
    {
        var tab = Page(name); var card = Card(); var y = 26;
        foreach (var field in fields)
        {
            card.Controls.Add(UiTheme.FieldLabel(field, 24, y + 5));
            card.Controls.Add(new TextBox { Location = new Point(260, y), Width = 460, PlaceholderText = "Chưa kết nối dữ liệu" }); y += 45;
        }
        var save = UiTheme.PrimaryButton("Lưu cấu hình"); save.SetBounds(24, y + 6, 138, 36); save.Click += (_, _) => Pending();
        var test = UiTheme.SecondaryButton("Kiểm tra kết nối"); test.SetBounds(172, y + 6, 150, 36); test.Click += (_, _) => Pending();
        card.Controls.AddRange([save, test]); tab.Controls.Add(card); return tab;
    }

    private TabPage LogPage(string name, IEnumerable<string> columns)
    {
        var tab = Page(name); var card = Card();
        var date = new DateTimePicker { Location = new Point(22, 22), Width = 160, Format = DateTimePickerFormat.Short };
        var level = Combo(new[] { "Tất cả mức độ", "Information", "Warning", "Error" }, 192, 22, 160);
        var filter = UiTheme.SecondaryButton("Lọc"); filter.SetBounds(362, 20, 86, 36); filter.Click += (_, _) => Pending();
        var details = UiTheme.SecondaryButton("Xem chi tiết"); details.SetBounds(754, 20, 156, 36); details.Click += (_, _) => Pending();
        var grid = Grid(columns.ToArray(), 76, 285);
        card.Controls.AddRange([date, level, filter, details, grid]); tab.Controls.Add(card); return tab;
    }

    private static TabPage Page(string text) => new() { Text = text, BackColor = UiTheme.MainBg, Padding = new Padding(12) };
    private static Panel Card()
    {
        var card = UiTheme.Card(936, 430); card.Dock = DockStyle.Top; return card;
    }
    private static ComboBox Combo(string[] items, int x, int y, int width)
    {
        var combo = new ComboBox { Location = new Point(x, y), Width = width, DropDownStyle = ComboBoxStyle.DropDownList };
        combo.Items.AddRange(items); combo.SelectedIndex = 0; return combo;
    }
    private static DataGridView Grid(string[] columns, int y, int height)
    {
        var grid = UiTheme.Grid(); grid.SetBounds(22, y, 888, height); foreach (var column in columns) grid.Columns.Add(column, column);
        grid.Rows.Add(columns.Select(_ => (object)"Chưa có dữ liệu — chờ API quản trị").ToArray()); return grid;
    }
    private static void Pending() => MessageBox.Show(PendingApi, "Giao diện quản trị", MessageBoxButtons.OK, MessageBoxIcon.Information);
    private static void ConfirmSensitive(string operation)
    {
        using var dialog = new Form { Text = "Xác nhận thao tác", StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(410, 185), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        dialog.Controls.Add(new Label { Text = $"{operation} là thao tác nhạy cảm.\nNhập lại mật khẩu để xác nhận.", AutoSize = true, Location = new Point(22, 22), Font = UiTheme.Body });
        dialog.Controls.Add(new TextBox { UseSystemPasswordChar = true, Location = new Point(22, 78), Width = 365, PlaceholderText = "Mật khẩu hiện tại" });
        var cancel = UiTheme.SecondaryButton("Hủy"); cancel.SetBounds(205, 125, 85, 34); cancel.DialogResult = DialogResult.Cancel;
        var confirm = UiTheme.DangerOutlineButton("Xác nhận"); confirm.SetBounds(300, 125, 87, 34); confirm.DialogResult = DialogResult.OK;
        dialog.Controls.AddRange([cancel, confirm]); dialog.AcceptButton = confirm; dialog.CancelButton = cancel;
        if (dialog.ShowDialog() == DialogResult.OK) Pending();
    }
}
