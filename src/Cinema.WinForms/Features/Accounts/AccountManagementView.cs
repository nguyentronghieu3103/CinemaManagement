using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Accounts;

/// <summary>
/// Quản lý tài khoản nội bộ: tìm kiếm, lọc, thêm, sửa, khóa/mở khóa và đặt lại mật khẩu.
/// Tài khoản khách: sửa họ tên, số điện thoại, email và khóa/mở khóa.
/// </summary>
internal sealed partial class AccountManagementView : ManagerView
{
    private const int PageSize = 50;

    private readonly InternalManagerApiClient api;

    private List<ManagerAccountRow> rows = [];
    private ManagerAccountRow? selected;
    private bool creating;
    private bool filling;
    /// <summary>Nội dung form lúc vừa hiện, để biết có phần chưa lưu không.</summary>
    private string shownForm = "";
    private int page = 1;
    private int totalPages = 1;

    internal AccountManagementView(InternalManagerApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = save;
        FormUi.DrawBorders(listCard, detailCard);
        FormUi.WireReveal(initialPassword, showInitialPassword);
        FormUi.SelectFirst(roleFilter, statusFilter, role);

        // ---- Sự kiện ----
        FormUi.OnTypingPaused(search, async () => { page = 1; await ReloadAsync(); });
        roleFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        statusFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        phone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
        login.TextChanged += (_, _) => ValidateLogin(required: false);
        displayName.TextChanged += (_, _) => FormUi.SetError(errDisplayName, null);
        email.TextChanged += (_, _) => FormUi.SetError(errEmail, null);
        phone.TextChanged += (_, _) =>
        {
            if (selected?.Role == "Customer")
                ValidatePhone(Blank(phone.Text));
            else
                FormUi.SetError(errPhone, null);
        };
        initialPassword.TextChanged += (_, _) => FormUi.SetError(errInitialPassword, null);
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadAsync(); } };
        add.Click += (_, _) => { if (ConfirmDiscard()) StartCreate(); };
        grid.SelectionChanged += (_, _) => RowSelected();
        save.Click += async (_, _) => await SaveAsync();
        toggleStatus.Click += async (_, _) => await ToggleStatusAsync();
        resetPassword.Click += async (_, _) => await ResetPasswordAsync();
        deleteAccount.Click += async (_, _) => await DeleteAccountAsync();

        StartCreate();
    }

    protected override Task LoadDataAsync()
    {
        creating = false; // lần đầu mở: hiện chi tiết tài khoản đầu tiên thay vì form thêm mới
        shownForm = FormState();
        return ReloadAsync();
    }

    private string FormState() => string.Join('\u001f', login.Text, displayName.Text, email.Text, phone.Text, employeeCode.Text,
        role.Text, initialPassword.Text);

    private bool HasUnsavedChanges => FormState() != shownForm;

    private bool ConfirmDiscard() => !HasUnsavedChanges || FormUi.Confirm(FindForm(), (creating
        ? "Tài khoản đang nhập chưa được tạo." : $"Tài khoản {selected?.LoginName} có thay đổi chưa lưu.") + "\n\nBỏ phần đang nhập?");

    /// <summary>Chọn dòng khác khi form có phần chưa lưu thì hỏi trước; không đồng ý thì quay lại dòng đang sửa.</summary>
    private void RowSelected()
    {
        if (filling || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not ManagerAccountRow row ||
            !creating && row.Id == selected?.Id)
            return;
        if (!HasUnsavedChanges)
        {
            ShowSelected();
            return;
        }
        // Lưới không cho đổi dòng ngay trong sự kiện chọn dòng.
        filling = true;
        BeginInvoke(() =>
        {
            bool discard = ConfirmDiscard();
            if (!discard)
                SelectRow(creating ? null : selected?.Id);
            filling = false;
            if (discard)
                ShowSelected();
        });
    }

    /// <summary>Chỉ tô dòng trong lưới, không đổi nội dung form.</summary>
    private bool SelectRow(int? id)
    {
        grid.ClearSelection();
        var match = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => ((ManagerAccountRow)row.Tag!).Id == id);
        if (match is null)
            return false;
        grid.CurrentCell = match.Cells[0];
        match.Selected = true;
        return true;
    }

    /// <summary>Tải lại danh sách. Không có <paramref name="selectId"/> (tìm, lọc, đổi trang) thì giữ nguyên phần chưa lưu.</summary>
    private async Task ReloadAsync(int? selectId = null)
    {
        string? roleCode = roleFilter.SelectedIndex > 0 ? FormUi.RoleCode(roleFilter.Text) : null;
        bool? active = statusFilter.SelectedIndex switch { 1 => true, 2 => false, _ => null };
        ManagerAccountPage? result = null;
        if (!await RunAsync(async () => result = await api.GetAccountsAsync(search.Text.Trim(), roleCode, active, page, PageSize, CancellationToken.None)) || result is null)
            return;

        rows = result.Items.ToList();
        totalPages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)PageSize));
        pageLabel.Text = $"Trang {page}/{totalPages} · {result.Total} tài khoản";
        prev.Enabled = page > 1;
        next.Enabled = page < totalPages;

        filling = true;
        grid.Rows.Clear();
        foreach (var row in rows)
        {
            int index = grid.Rows.Add(row.LoginName, row.DisplayName, FormUi.RoleLabel(row.Role), row.Email ?? "",
                row.IsActive ? "Hoạt động" : "Đã khóa");
            grid.Rows[index].Tag = row;
            grid.Rows[index].Cells[colStatus.Index].Style.ForeColor = row.IsActive ? UiTheme.Success : UiTheme.Danger;
        }

        // Chọn lại dòng vừa lưu (hoặc dòng đầu) rồi hiện chi tiết; Rows.Add không luôn bắn SelectionChanged.
        bool keepForm = selectId is null && (creating || HasUnsavedChanges);
        bool found = SelectRow(keepForm ? creating ? null : selected?.Id : selectId);
        if (!keepForm && !found && rows.Count > 0)
            SelectRow(rows[0].Id);
        filling = false;
        if (keepForm)
            return;
        if (rows.Count > 0)
            ShowSelected();
        else
        {
            StartCreate();
            search.Focus();
        }
    }

    private void ClearErrors()
    {
        FormUi.SetError(errLogin, null);
        FormUi.SetError(errDisplayName, null);
        FormUi.SetError(errEmail, null);
        FormUi.SetError(errPhone, null);
        FormUi.SetError(errInitialPassword, null);
    }

    private void ShowSelected()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not ManagerAccountRow row)
            return;
        creating = false;
        selected = row;
        ClearErrors();
        bool internalRole = FormUi.Roles.Any(r => r.Code == row.Role);
        SetLoginReadOnly(!internalRole);
        detailTitle.Text = "CHI TIẾT TÀI KHOẢN";
        login.Text = row.LoginName;
        displayName.Text = row.DisplayName;
        email.Text = row.Email ?? "";
        phone.Text = row.Phone ?? "";
        employeeCode.Text = row.EmployeeCode ?? "";

        ShowStaffFields(internalRole);
        if (internalRole)
            role.SelectedItem = FormUi.RoleLabel(row.Role);
        else
            role.SelectedIndex = -1;
        customerNote.Visible = !internalRole;
        initialPasswordHost.Visible = initialPasswordLabel.Visible = false;
        save.Enabled = true;
        toggleStatus.Text = row.IsActive ? "Khóa" : "Mở khóa";
        toggleStatus.Visible = true;
        resetPassword.Visible = deleteAccount.Visible = internalRole;
        save.Text = "LƯU THAY ĐỔI (F2)";
        initialPassword.Clear();
        shownForm = FormState();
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
        shownForm = FormState();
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
        FormUi.SetError(errLogin, valid ? null : InternalLoginNameRules.ErrorMessage);
        return valid;
    }

    private bool ValidatePhone(string? number)
    {
        bool customer = selected?.Role == "Customer";
        string? error = null;
        if (customer && number != selected!.Phone && !CustomerPhoneRules.IsValid(number))
            error = number is null ? CustomerPhoneRules.MissingNumberMessage : CustomerPhoneRules.InvalidNumberMessage;
        else if (number is not null && !FormUi.IsValidPhone(number))
            error = customer ? CustomerPhoneRules.InvalidNumberMessage : "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.";
        FormUi.SetError(errPhone, error);
        return error is null;
    }

    private async Task SaveAsync()
    {
        ClearErrors();
        bool customer = !creating && selected?.Role == "Customer";
        string? roleCode = customer ? selected!.Role : FormUi.RoleCode(role.Text);
        bool valid = ValidateLogin(required: true);
        if (displayName.Text.Trim().Length is < 2 or > 120)
        {
            FormUi.SetError(errDisplayName, "Nhập họ tên từ 2 đến 120 ký tự.");
            valid = false;
        }
        string trimmedEmail = email.Text.Trim();
        if (!customer && trimmedEmail.Length == 0)
        {
            FormUi.SetError(errEmail, "Vui lòng nhập email.");
            valid = false;
        }
        else if (customer && trimmedEmail.Length == 0 && selected!.Email is not null)
        {
            FormUi.SetError(errEmail, "Không được để trống email của khách.");
            valid = false;
        }
        else if (trimmedEmail.Length > 0 && !FormUi.IsValidEmail(trimmedEmail))
        {
            FormUi.SetError(errEmail, "Email không đúng định dạng (vd: ten@domain.com).");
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
                FormUi.SetError(errInitialPassword, "Vui lòng nhập mật khẩu ban đầu.");
                valid = false;
            }
            else if (!InternalPasswordRules.IsValid(pwd))
            {
                FormUi.SetError(errInitialPassword, InternalPasswordRules.ErrorMessage);
                valid = false;
            }
        }
        if (roleCode is null)
            valid = false;

        if (!valid)
            return;
        if (!creating && selected is null)
            return;
        if (selected is { Role: "Manager", IsActive: true } && roleCode != "Manager")
        {
            if (await LoadWorkAsync(selected.Id) is not { } work || work.LeavesOneManager &&
                !FormUi.Confirm(FindForm(), $"Đổi {selected.LoginName} sang {role.Text}?{OneManagerWarning}"))
                return;
        }

        var input = new ManagerAccountInput(login.Text.Trim(), displayName.Text.Trim(), Blank(email.Text), savedPhone,
            Blank(employeeCode.Text), roleCode!, creating ? initialPassword.Text : null, selected?.DisplayName);
        string? oldLogin = selected?.LoginName;
        ManagerAccountRow? saved = null;
        bool ok = await RunAsync(async () => saved = creating
            ? await api.CreateAccountAsync(input, CancellationToken.None)
            : await api.UpdateAccountAsync(selected!.Id, input, CancellationToken.None));
        if (!ok || saved is null)
            return;

        FormUi.Info(FindForm(), creating
            ? $"Đã tạo tài khoản {saved.LoginName}. Người dùng phải đổi mật khẩu ở lần đăng nhập đầu." +
              (saved.Role == "Manager" ? "\n\nTài khoản này không duyệt được khoản hoàn tiền do bạn tạo." : "")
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
        if (await LoadWorkAsync(row.Id) is not { } work)
            return;
        string warning = work.LeavesOneManager && row.IsActive ? OneManagerWarning : "";
        if (!FormUi.Confirm(FindForm(), $"Xóa hẳn tài khoản \"{row.LoginName}\" ({row.DisplayName})?\nThao tác này không hoàn tác được. Nếu tài khoản đã phát sinh hóa đơn/ca làm, hãy dùng chức năng Khóa thay thế.{warning}"))
            return;
        if (await RunAsync(() => api.DeleteAccountAsync(row.Id, CancellationToken.None)))
        {
            FormUi.Info(FindForm(), $"Đã xóa tài khoản {row.LoginName}.");
            shownForm = FormState();
            await ReloadAsync();
        }
    }

    private async Task ToggleStatusAsync()
    {
        if (selected is not { } row || !ConfirmDiscard())
            return;
        string verb = row.IsActive ? "khóa" : "mở khóa";
        string effect = row is { Role: "Customer", IsActive: true }
            ? "\nKhách bị đăng xuất khỏi web và không đăng nhập lại được cho đến khi mở khóa. Vé đã mua vẫn còn hiệu lực." : "";
        if (row is { IsActive: true, Role: not "Customer" })
        {
            if (await LoadWorkAsync(row.Id) is not { } work)
                return;
            effect = WorkWarning(work);
        }
        if (!FormUi.Confirm(FindForm(), $"Bạn chắc chắn muốn {verb} tài khoản {row.LoginName}?{effect}"))
            return;
        if (await RunAsync(() => api.SetAccountStatusAsync(row.Id, !row.IsActive, CancellationToken.None)))
            await ReloadAsync(row.Id);
    }

    private const string OneManagerWarning = "\n\n⚠ Rạp sẽ chỉ còn một Quản lý đang hoạt động. Khoản hoàn tiền do người đó tạo " +
        "(hủy suất, khóa ghế đã bán) sẽ không có ai duyệt.";

    private async Task<ManagerAccountWork?> LoadWorkAsync(int id)
    {
        ManagerAccountWork? work = null;
        return await RunAsync(async () => work = await api.GetAccountWorkAsync(id, CancellationToken.None)) ? work : null;
    }

    /// <summary>Khóa giữa ca vẫn được (có khi cần khóa gấp), nhưng phải biết việc gì còn dở.</summary>
    private static string WorkWarning(ManagerAccountWork work)
    {
        string text = string.Concat(work.Shifts.Select(shift => shift.NeedsRecount
            ? $"\n\nNhân viên còn ca {shift.Code} ở quầy {shift.Terminal} đang chờ đếm lại quỹ."
            : $"\n\nNhân viên đang mở ca {shift.Code} ở quầy {shift.Terminal}. Quầy vẫn bị chiếm cho đến khi ca được đóng."));
        if (work.Shifts.Count > 0)
            text += "\nSau khi khóa, vào mục Ca làm để đóng ca hộ.";
        if (work.HasPendingOrder)
            text += "\n\nNhân viên đang có đơn chờ thanh toán. Khóa ngay thì đơn này bị dừng giữa chừng.";
        if (work.LeavesOneManager)
            text += OneManagerWarning;
        return text;
    }

    private async Task ResetPasswordAsync()
    {
        if (selected is not { } row)
            return;
        using var dialog = new PasswordResetDialog(row.LoginName);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;
        var input = new ManagerPasswordResetInput(dialog.CurrentPassword, dialog.NewPassword, dialog.MustChangePassword);
        if (await RunAsync(() => api.ResetPasswordAsync(row.Id, input, CancellationToken.None)))
            FormUi.Info(FindForm(), $"Đã đặt lại mật khẩu cho {row.LoginName}.");
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
