using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Quản lý tài khoản nội bộ: tìm kiếm, lọc, thêm, sửa, khóa/mở khóa và đặt lại mật khẩu.
/// Tài khoản khách: sửa họ tên, số điện thoại, email và khóa/mở khóa.
/// </summary>
internal sealed partial class AccountManagementView : AdminView
{
    private const int PageSize = 50;

    private readonly InternalAdminApiClient api;

    private List<AdminAccountRow> rows = [];
    private AdminAccountRow? selected;
    private bool creating;
    private int page = 1;
    private int totalPages = 1;

    internal AccountManagementView(InternalAdminApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = save;
        AdminUi.DrawBorders(listCard, detailCard);
        AdminUi.WireReveal(initialPassword, showInitialPassword);
        AdminUi.SelectFirst(roleFilter, statusFilter, role);

        // ---- Sự kiện ----
        AdminUi.OnTypingPaused(search, async () => { page = 1; await ReloadAsync(); });
        roleFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        statusFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        phone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
        login.TextChanged += (_, _) => ValidateLogin(required: false);
        displayName.TextChanged += (_, _) => AdminUi.SetError(errDisplayName, null);
        email.TextChanged += (_, _) => AdminUi.SetError(errEmail, null);
        phone.TextChanged += (_, _) =>
        {
            if (selected?.Role == "Customer")
                ValidatePhone(Blank(phone.Text));
            else
                AdminUi.SetError(errPhone, null);
        };
        initialPassword.TextChanged += (_, _) => AdminUi.SetError(errInitialPassword, null);
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadAsync(); } };
        add.Click += (_, _) => StartCreate();
        grid.SelectionChanged += (_, _) => ShowSelected();
        save.Click += async (_, _) => await SaveAsync();
        toggleStatus.Click += async (_, _) => await ToggleStatusAsync();
        resetPassword.Click += async (_, _) => await ResetPasswordAsync();
        deleteAccount.Click += async (_, _) => await DeleteAccountAsync();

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
            grid.Rows[index].Cells[colStatus.Index].Style.ForeColor = row.IsActive ? UiTheme.Success : UiTheme.Danger;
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

    private void ClearErrors()
    {
        AdminUi.SetError(errLogin, null);
        AdminUi.SetError(errDisplayName, null);
        AdminUi.SetError(errEmail, null);
        AdminUi.SetError(errPhone, null);
        AdminUi.SetError(errInitialPassword, null);
    }

    private void ShowSelected()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminAccountRow row)
            return;
        creating = false;
        selected = row;
        ClearErrors();
        bool internalRole = AdminUi.Roles.Any(r => r.Code == row.Role);
        SetLoginReadOnly(!internalRole);
        detailTitle.Text = "CHI TIẾT TÀI KHOẢN";
        login.Text = row.LoginName;
        displayName.Text = row.DisplayName;
        email.Text = row.Email ?? "";
        phone.Text = row.Phone ?? "";
        employeeCode.Text = row.EmployeeCode ?? "";

        ShowStaffFields(internalRole);
        if (internalRole)
            role.SelectedItem = AdminUi.RoleLabel(row.Role);
        else
            role.SelectedIndex = -1;
        customerNote.Visible = !internalRole;
        initialPasswordHost.Visible = initialPasswordLabel.Visible = false;
        save.Enabled = true;
        toggleStatus.Text = row.IsActive ? "Khóa" : "Mở khóa";
        toggleStatus.Visible = true;
        resetPassword.Visible = deleteAccount.Visible = internalRole;
        save.Text = "LƯU THAY ĐỔI (F2)";
    }

    private void StartCreate()
    {
        creating = true;
        selected = null;
        ClearErrors();
        grid.ClearSelection();
        detailTitle.Text = "THÊM TÀI KHOẢN";
        foreach (var box in new[] { login, displayName, email, phone, employeeCode, initialPassword })
            box.Clear();
        SetLoginReadOnly(false);
        ShowStaffFields(true);
        role.SelectedIndex = 0;
        customerNote.Visible = false;
        initialPasswordHost.Visible = initialPasswordLabel.Visible = true;
        resetPassword.Visible = toggleStatus.Visible = deleteAccount.Visible = false;
        save.Enabled = true;
        save.Text = "TẠO TÀI KHOẢN (F2)";
        login.Focus();
    }

    /// <summary>Khách hàng không có mã nhân viên và không đổi được vai trò, nên ẩn hai ô này.</summary>
    private void ShowStaffFields(bool visible)
    {
        employeeCodeLabel.Visible = employeeCode.Visible = visible;
        roleLabel.Visible = role.Visible = visible;
    }

    private void SetLoginReadOnly(bool readOnly)
    {
        login.ReadOnly = readOnly;
        login.BackColor = readOnly ? UiTheme.MainBg : UiTheme.CardBg;
    }

    private bool ValidateLogin(bool required)
    {
        bool valid = login.ReadOnly || (login.Text.Length == 0 && !required) || InternalLoginNameRules.IsValid(login.Text);
        AdminUi.SetError(errLogin, valid ? null : InternalLoginNameRules.ErrorMessage);
        return valid;
    }

    private bool ValidatePhone(string? number)
    {
        bool customer = selected?.Role == "Customer";
        string? error = null;
        if (customer && number != selected!.Phone && !CustomerPhoneRules.IsValid(number))
            error = number is null ? CustomerPhoneRules.MissingNumberMessage : CustomerPhoneRules.InvalidNumberMessage;
        else if (number is not null && !AdminUi.IsValidPhone(number))
            error = customer ? CustomerPhoneRules.InvalidNumberMessage : "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.";
        AdminUi.SetError(errPhone, error);
        return error is null;
    }

    private async Task SaveAsync()
    {
        ClearErrors();
        bool customer = !creating && selected?.Role == "Customer";
        string? roleCode = customer ? selected!.Role : AdminUi.RoleCode(role.Text);
        bool valid = ValidateLogin(required: true);
        if (displayName.Text.Trim().Length is < 2 or > 120)
        {
            AdminUi.SetError(errDisplayName, "Nhập họ tên từ 2 đến 120 ký tự.");
            valid = false;
        }
        string trimmedEmail = email.Text.Trim();
        if (!customer && trimmedEmail.Length == 0)
        {
            AdminUi.SetError(errEmail, "Vui lòng nhập email.");
            valid = false;
        }
        else if (customer && trimmedEmail.Length == 0 && selected!.Email is not null)
        {
            AdminUi.SetError(errEmail, "Không được để trống email của khách.");
            valid = false;
        }
        else if (trimmedEmail.Length > 0 && !AdminUi.IsValidEmail(trimmedEmail))
        {
            AdminUi.SetError(errEmail, "Email không đúng định dạng (vd: ten@domain.com).");
            valid = false;
        }
        string? savedPhone = Blank(phone.Text);
        if (!ValidatePhone(savedPhone))
            valid = false;
        if (creating)
        {
            string pwd = initialPassword.Text;
            if (string.IsNullOrEmpty(pwd))
            {
                AdminUi.SetError(errInitialPassword, "Vui lòng nhập mật khẩu ban đầu.");
                valid = false;
            }
            else if (!InternalPasswordRules.IsValid(pwd))
            {
                AdminUi.SetError(errInitialPassword, InternalPasswordRules.ErrorMessage);
                valid = false;
            }
        }
        if (roleCode is null)
            valid = false;

        if (!valid)
            return;
        if (!creating && selected is null)
            return;

        var input = new AdminAccountInput(login.Text.Trim(), displayName.Text.Trim(), Blank(email.Text), savedPhone,
            Blank(employeeCode.Text), roleCode!, creating ? initialPassword.Text : null, selected?.DisplayName);
        string? oldLogin = selected?.LoginName;
        AdminAccountRow? saved = null;
        bool ok = await RunAsync(async () => saved = creating
            ? await api.CreateAccountAsync(input, CancellationToken.None)
            : await api.UpdateAccountAsync(selected!.Id, input, CancellationToken.None));
        if (!ok || saved is null)
            return;

        AdminUi.Info(FindForm(), creating
            ? $"Đã tạo tài khoản {saved.LoginName}. Người dùng phải đổi mật khẩu ở lần đăng nhập đầu."
            : customer && saved.LoginName != oldLogin
                ? $"Đã lưu. Từ giờ khách đăng nhập web bằng {saved.LoginName}, mật khẩu giữ nguyên."
                : $"Đã lưu tài khoản {saved.LoginName}.");
        creating = false;
        await ReloadAsync(saved.Id);
    }

    private async Task DeleteAccountAsync()
    {
        if (selected is not { } row)
            return;
        if (!AdminUi.Confirm(FindForm(), $"Xóa hẳn tài khoản \"{row.LoginName}\" ({row.DisplayName})?\nThao tác này không hoàn tác được. Nếu tài khoản đã phát sinh hóa đơn/ca làm, hãy dùng chức năng Khóa thay thế."))
            return;
        if (await RunAsync(() => api.DeleteAccountAsync(row.Id, CancellationToken.None)))
        {
            AdminUi.Info(FindForm(), $"Đã xóa tài khoản {row.LoginName}.");
            await ReloadAsync();
        }
    }

    private async Task ToggleStatusAsync()
    {
        if (selected is not { } row)
            return;
        string verb = row.IsActive ? "khóa" : "mở khóa";
        string effect = row is { Role: "Customer", IsActive: true }
            ? "\nKhách bị đăng xuất khỏi web và không đăng nhập lại được cho đến khi mở khóa. Vé đã mua vẫn còn hiệu lực." : "";
        if (row is { IsActive: true, Role: not "Customer" })
        {
            AdminAccountWork? work = null;
            if (!await RunAsync(async () => work = await api.GetAccountWorkAsync(row.Id, CancellationToken.None)) || work is null)
                return;
            effect = WorkWarning(work);
        }
        if (!AdminUi.Confirm(FindForm(), $"Bạn chắc chắn muốn {verb} tài khoản {row.LoginName}?{effect}"))
            return;
        if (await RunAsync(() => api.SetAccountStatusAsync(row.Id, !row.IsActive, CancellationToken.None)))
            await ReloadAsync(row.Id);
    }

    /// <summary>Khóa giữa ca vẫn được (có khi cần khóa gấp), nhưng Admin phải biết việc gì còn dở.</summary>
    private static string WorkWarning(AdminAccountWork work)
    {
        string text = string.Concat(work.Shifts.Select(shift => shift.NeedsRecount
            ? $"\n\nNhân viên còn ca {shift.Code} ở quầy {shift.Terminal} đang chờ đếm lại quỹ."
            : $"\n\nNhân viên đang mở ca {shift.Code} ở quầy {shift.Terminal}. Quầy vẫn bị chiếm cho đến khi ca được đóng."));
        if (work.Shifts.Count > 0)
            text += "\nSau khi khóa, vào mục Duyệt ca để đóng ca hộ.";
        if (work.HasPendingOrder)
            text += "\n\nNhân viên đang có đơn chờ thanh toán. Khóa ngay thì đơn này bị dừng giữa chừng.";
        return text;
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

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
