using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Quản lý tài khoản nội bộ: tìm kiếm, lọc, thêm, sửa, khóa/mở khóa và đặt lại mật khẩu.</summary>
internal sealed class AccountManagementView : AdminView
{
    private const int PageSize = 50;

    private readonly InternalAdminApiClient api;
    private readonly TextBox search = AdminUi.Text("Tìm tên, tài khoản, email…", 100);
    private readonly ComboBox roleFilter = ManagerUi.FilterBox(140, "Mọi vai trò", "Admin", "Quản lý", "Nhân viên");
    private readonly ComboBox statusFilter = ManagerUi.FilterBox(150, "Mọi trạng thái", "Đang hoạt động", "Đã khóa");
    private readonly DataGridView grid = AdminUi.Grid(("login", "Tên đăng nhập", 90), ("name", "Họ tên", 120),
        ("role", "Vai trò", 70), ("email", "Email", 120), ("status", "Trạng thái", 80));
    private readonly Label pageLabel = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Margin = new Padding(8, 10, 8, 0) };
    private readonly Button prev = AdminUi.Sized(UiTheme.SecondaryButton("‹"), 40);
    private readonly Button next = AdminUi.Sized(UiTheme.SecondaryButton("›"), 40);

    private readonly Label detailTitle = new() { Font = UiTheme.H3, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new Point(18, 18) };
    private readonly TextBox login = AdminUi.Text(maxLength: 50);
    private readonly TextBox displayName = AdminUi.Text(maxLength: 120);
    private readonly TextBox email = AdminUi.Text(maxLength: 254);
    private readonly TextBox phone = AdminUi.Text("10 chữ số, bắt đầu bằng 0", 10);
    private readonly TextBox employeeCode = new() { ReadOnly = true, PlaceholderText = "Tự sinh khi lưu", BackColor = UiTheme.MainBg, TabStop = false };
    private readonly ComboBox role = ManagerUi.FilterBox(200, "Nhân viên", "Quản lý", "Admin");
    private readonly TextBox initialPassword = new() { PlaceholderText = "≥ 12 ký tự, có hoa, thường, số" };
    private readonly Panel initialPasswordHost;
    private readonly Label initialPasswordLabel = new() { Text = "Mật khẩu ban đầu", AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small };
    private readonly Button resetPassword = AdminUi.Sized(UiTheme.SecondaryButton("Đặt lại MK"), 110);
    private readonly Button toggleStatus = AdminUi.Sized(UiTheme.DangerOutlineButton("Khóa"), 100);
    private readonly Button save = AdminUi.SaveButton();

    private List<AdminAccountRow> rows = [];
    private AdminAccountRow? selected;
    private bool creating;
    private int page = 1;
    private int totalPages = 1;

    internal AccountManagementView(InternalAdminApiClient api) : base("Quản lý tài khoản")
    {
        this.api = api;
        SaveShortcut = save;

        // ---- Danh sách bên trái ----
        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        search.Width = 230;
        search.Margin = new Padding(0, 4, 8, 0);
        roleFilter.Margin = statusFilter.Margin = new Padding(0, 4, 8, 0);
        var add = AdminUi.Sized(UiTheme.PrimaryButton("+ Thêm tài khoản"), 150);
        toolbar.Controls.AddRange([search, roleFilter, statusFilter, add]);

        var pager = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
        pager.Controls.AddRange([next, pageLabel, prev]);

        list.Controls.Add(grid);
        list.Controls.Add(pager);
        list.Controls.Add(toolbar);

        // ---- Chi tiết bên phải ----
        var detail = AdminUi.Card(dock: DockStyle.Right, size: 340);
        detail.Padding = new Padding(18, 50, 18, 16);
        detail.Controls.Add(detailTitle);
        var fields = AdminUi.FieldStack();
        AdminUi.AddField(fields, "Tên đăng nhập", login);
        AdminUi.AddField(fields, "Họ tên", displayName);
        AdminUi.AddField(fields, "Email", email);
        AdminUi.AddField(fields, "Số điện thoại", phone);
        AdminUi.AddField(fields, "Mã nhân viên", employeeCode);
        AdminUi.AddField(fields, "Vai trò", role);
        initialPasswordLabel.Margin = new Padding(0, 8, 0, 2);
        fields.Controls.Add(initialPasswordLabel);
        initialPasswordHost = AdminUi.WithReveal(initialPassword);
        initialPasswordHost.Dock = DockStyle.Top;
        fields.Controls.Add(initialPasswordHost);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 12, 0, 0) };
        actions.Controls.AddRange([resetPassword, toggleStatus]);

        detail.Controls.Add(save);
        detail.Controls.Add(actions);
        detail.Controls.Add(fields);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(detail);

        // ---- Sự kiện ----
        AdminUi.OnTypingPaused(search, async () => { page = 1; await ReloadAsync(); });
        roleFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        statusFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        phone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadAsync(); } };
        add.Click += (_, _) => StartCreate();
        grid.SelectionChanged += (_, _) => ShowSelected();
        save.Click += async (_, _) => await SaveAsync();
        toggleStatus.Click += async (_, _) => await ToggleStatusAsync();
        resetPassword.Click += async (_, _) => await ResetPasswordAsync();

        StartCreate();
    }

    protected override Task LoadDataAsync()
    {
        creating = false; // lần đầu mở: hiện chi tiết tài khoản đầu tiên thay vì form thêm mới
        return ReloadAsync();
    }

    private async Task ReloadAsync(int? selectId = null)
    {
        string? roleCode = roleFilter.SelectedIndex > 0 ? AdminUi.RoleCode(roleFilter.Text) : null;
        bool? active = statusFilter.SelectedIndex switch { 1 => true, 2 => false, _ => null };
        AdminAccountPage? result = null;
        if (!await RunAsync(async () => result = await api.GetAccountsAsync(search.Text.Trim(), roleCode, active, page, PageSize, CancellationToken.None)) || result is null)
            return;

        rows = result.Items.ToList();
        totalPages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)PageSize));
        pageLabel.Text = $"Trang {page}/{totalPages} · {result.Total} tài khoản";
        prev.Enabled = page > 1;
        next.Enabled = page < totalPages;

        grid.Rows.Clear();
        foreach (var row in rows)
        {
            int index = grid.Rows.Add(row.LoginName, row.DisplayName, AdminUi.RoleLabel(row.Role), row.Email ?? "",
                row.IsActive ? "Hoạt động" : "Đã khóa");
            grid.Rows[index].Tag = row;
            grid.Rows[index].Cells["status"].Style.ForeColor = row.IsActive ? UiTheme.Success : UiTheme.Danger;
        }

        // Chọn lại dòng vừa lưu (hoặc dòng đầu) rồi hiện chi tiết; Rows.Add không luôn bắn SelectionChanged.
        grid.ClearSelection();
        var target = selectId is { } id
            ? grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((AdminAccountRow)r.Tag!).Id == id)
            : null;
        target ??= !creating && grid.Rows.Count > 0 ? grid.Rows[0] : null;
        if (target is not null)
        {
            target.Selected = true;
            grid.CurrentCell = target.Cells[0];
            ShowSelected();
        }
        else if (grid.Rows.Count == 0)
            StartCreate();
    }

    private void ShowSelected()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminAccountRow row)
            return;
        creating = false;
        selected = row;
        detailTitle.Text = "CHI TIẾT TÀI KHOẢN";
        login.Text = row.LoginName;
        displayName.Text = row.DisplayName;
        email.Text = row.Email ?? "";
        phone.Text = row.Phone ?? "";
        employeeCode.Text = row.EmployeeCode ?? "";

        bool internalRole = AdminUi.Roles.Any(r => r.Code == row.Role);
        role.SelectedItem = AdminUi.RoleLabel(row.Role);
        initialPasswordHost.Visible = initialPasswordLabel.Visible = false;
        resetPassword.Enabled = toggleStatus.Enabled = save.Enabled = internalRole;
        toggleStatus.Text = row.IsActive ? "Khóa" : "Mở khóa";
        toggleStatus.Visible = true;
        resetPassword.Visible = true;
    }

    private void StartCreate()
    {
        creating = true;
        selected = null;
        grid.ClearSelection();
        detailTitle.Text = "THÊM TÀI KHOẢN";
        foreach (var box in new[] { login, displayName, email, phone, employeeCode, initialPassword })
            box.Clear();
        role.SelectedIndex = 0;
        initialPasswordHost.Visible = initialPasswordLabel.Visible = true;
        resetPassword.Visible = toggleStatus.Visible = false;
        save.Enabled = true;
        login.Focus();
    }

    private async Task SaveAsync()
    {
        string? roleCode = AdminUi.RoleCode(role.Text);
        if (string.IsNullOrWhiteSpace(login.Text) || string.IsNullOrWhiteSpace(displayName.Text) || roleCode is null)
        {
            AdminUi.Info(FindForm(), "Cần nhập tên đăng nhập, họ tên và chọn vai trò.");
            return;
        }
        if (!creating && selected is null)
            return;
        if (phone.Text.Trim().Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(phone.Text.Trim(), "^0[0-9]{9}$"))
        {
            AdminUi.Info(FindForm(), "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
            phone.Focus();
            return;
        }

        var input = new AdminAccountInput(login.Text.Trim(), displayName.Text.Trim(), Blank(email.Text), Blank(phone.Text),
            Blank(employeeCode.Text), roleCode, creating ? initialPassword.Text : null);
        AdminAccountRow? saved = null;
        bool ok = await RunAsync(async () => saved = creating
            ? await api.CreateAccountAsync(input, CancellationToken.None)
            : await api.UpdateAccountAsync(selected!.Id, input, CancellationToken.None));
        if (!ok || saved is null)
            return;

        AdminUi.Info(FindForm(), creating
            ? $"Đã tạo tài khoản {saved.LoginName}. Người dùng phải đổi mật khẩu ở lần đăng nhập đầu."
            : $"Đã lưu tài khoản {saved.LoginName}.");
        creating = false;
        await ReloadAsync(saved.Id);
    }

    private async Task ToggleStatusAsync()
    {
        if (selected is not { } row)
            return;
        string verb = row.IsActive ? "khóa" : "mở khóa";
        if (!AdminUi.Confirm(FindForm(), $"Bạn chắc chắn muốn {verb} tài khoản {row.LoginName}?"))
            return;
        if (await RunAsync(() => api.SetAccountStatusAsync(row.Id, !row.IsActive, CancellationToken.None)))
            await ReloadAsync(row.Id);
    }

    private async Task ResetPasswordAsync()
    {
        if (selected is not { } row)
            return;
        using var dialog = new AdminPasswordResetDialog(row.LoginName);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;
        var input = new AdminPasswordResetInput(dialog.CurrentPassword, dialog.NewPassword, dialog.MustChangePassword);
        if (await RunAsync(() => api.ResetPasswordAsync(row.Id, input, CancellationToken.None)))
            AdminUi.Info(FindForm(), $"Đã đặt lại mật khẩu cho {row.LoginName}.");
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // AccountManagementView
        // 
        Name = "AccountManagementView";
        Size = new Size(914, 409);
        ResumeLayout(false);

    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
