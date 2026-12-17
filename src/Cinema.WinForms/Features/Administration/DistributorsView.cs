using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Nhà phát hành / chủ bản quyền: thêm, sửa (đổi tên cập nhật luôn các phim), xóa khi chưa gắn phim.</summary>
internal sealed class DistributorsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly TextBox search = AdminUi.Text("Tìm nhà phát hành, người liên hệ…", 100);
    private readonly DataGridView grid = AdminUi.Grid(("name", "Nhà phát hành", 150), ("contact", "Người liên hệ", 100),
        ("phone", "Điện thoại", 70), ("email", "Email", 120), ("movies", "Số phim", 45), ("approved", "Đang chiếu được", 60),
        ("latest", "Bản quyền xa nhất", 75));
    private readonly DataGridView movies = AdminUi.Grid(("title", "Phim", 150), ("license", "Cấp phép", 80), ("period", "Bản quyền", 120));
    private readonly Label detailTitle = new() { Font = UiTheme.H3, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new System.Drawing.Point(18, 18), UseMnemonic = false };
    private readonly TextBox name = AdminUi.Text(maxLength: 160);
    private readonly TextBox contact = AdminUi.Text(maxLength: 120);
    private readonly TextBox phone = AdminUi.Text("10 chữ số, bắt đầu bằng 0", 10);
    private readonly TextBox email = AdminUi.Text(maxLength: 254);
    private readonly TextBox note = new() { Multiline = true, Height = 56, MaxLength = 500, ScrollBars = ScrollBars.Vertical };
    private readonly Label errName;
    private readonly Label errPhone;
    private readonly Label errEmail;
    private readonly Button save = UiTheme.SuccessButton("LƯU (F2)");
    private readonly Button delete = UiTheme.DangerOutlineButton("Xóa nhà phát hành");
    private AdminDistributorRow[] rows = [];
    private AdminDistributorRow? current;

    internal DistributorsView(InternalAdminApiClient api) : base("Nhà phát hành")
    {
        this.api = api;
        SaveShortcut = save;

        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        search.Width = 260;
        search.Margin = new Padding(0, 4, 8, 0);
        var add = AdminUi.Sized(UiTheme.PrimaryButton("+ Thêm nhà phát hành"), 180);
        toolbar.Controls.AddRange([search, add]);
        list.Controls.Add(grid);
        list.Controls.Add(toolbar);

        var detail = AdminUi.Card(dock: DockStyle.Right, size: 460);
        detail.Padding = new Padding(18, 50, 18, 16);
        detail.Controls.Add(detailTitle);
        var fields = AdminUi.FieldStack();
        errName = AdminUi.AddFieldWithError(fields, "Tên nhà phát hành *", name);
        AdminUi.AddField(fields, "Người liên hệ", contact);
        errPhone = AdminUi.AddFieldWithError(fields, "Điện thoại", phone);
        errEmail = AdminUi.AddFieldWithError(fields, "Email", email);
        AdminUi.AddField(fields, "Ghi chú hợp đồng", note);
        var actions = new TableLayoutPanel { Dock = DockStyle.Top, Height = 50, ColumnCount = 2, Padding = new Padding(0, 10, 0, 0) };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        save.Dock = delete.Dock = DockStyle.Fill;
        actions.Controls.Add(save, 0, 0);
        actions.Controls.Add(delete, 1, 0);
        fields.Controls.Add(actions);
        fields.Controls.Add(AdminUi.Section("Phim của nhà phát hành"));
        detail.Controls.Add(movies);
        detail.Controls.Add(fields);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(detail);

        AdminUi.OnTypingPaused(search, () => { Render(current?.Id); return Task.CompletedTask; }, 250);
        add.Click += (_, _) => StartCreate();
        grid.CellClick += async (_, e) => { if (e.RowIndex >= 0) await ShowSelectedAsync(); };
        grid.KeyUp += async (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) await ShowSelectedAsync(); };
        phone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
        name.TextChanged += (_, _) => AdminUi.SetError(errName, null);
        phone.TextChanged += (_, _) => AdminUi.SetError(errPhone, null);
        email.TextChanged += (_, _) => AdminUi.SetError(errEmail, null);
        save.Click += async (_, _) => await SaveAsync();
        delete.Click += async (_, _) => await DeleteAsync();
        StartCreate();
    }

    protected override Task LoadDataAsync() => ReloadAsync(null);

    private async Task ReloadAsync(int? selectId)
    {
        AdminDistributorRow[]? result = null;
        if (!await RunAsync(async () => result = await api.GetDistributorsAsync(CancellationToken.None)) || result is null)
            return;
        rows = result;
        Render(selectId ?? (rows.Length > 0 ? (int?)rows[0].Id : null));
        await ShowSelectedAsync();
    }

    private void Render(int? selectId)
    {
        string text = search.Text.Trim();
        grid.Rows.Clear();
        foreach (var row in rows.Where(r => text.Length == 0 ||
                                            r.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                                            (r.ContactName?.Contains(text, StringComparison.CurrentCultureIgnoreCase) ?? false)))
        {
            int index = grid.Rows.Add(row.Name, row.ContactName ?? "", row.Phone ?? "", row.Email ?? "", row.Movies,
                row.ApprovedMovies, row.LatestLicenseEnd?.ToString("dd/MM/yyyy") ?? "—");
            grid.Rows[index].Tag = row;
        }
        grid.ClearSelection();
        if (grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((AdminDistributorRow)r.Tag!).Id == selectId) is { } match)
        {
            grid.CurrentCell = match.Cells[0];
            match.Selected = true;
        }
    }

    private void ClearErrors()
    {
        AdminUi.SetError(errName, null);
        AdminUi.SetError(errPhone, null);
        AdminUi.SetError(errEmail, null);
    }

    private async Task ShowSelectedAsync()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminDistributorRow row)
            return;
        current = row;
        ClearErrors();
        detailTitle.Text = "THÔNG TIN NHÀ PHÁT HÀNH";
        name.Text = row.Name;
        contact.Text = row.ContactName ?? "";
        phone.Text = row.Phone ?? "";
        email.Text = row.Email ?? "";
        note.Text = row.Note ?? "";
        delete.Visible = true;
        delete.Enabled = row.Movies == 0;
        movies.Rows.Clear();

        AdminMoviePage? page = null;
        if (row.Movies == 0 ||
            !await RunAsync(async () => page = await api.GetMoviesAsync(null, null, row.Name, 1, 100, CancellationToken.None)) ||
            page is null || current?.Id != row.Id)
            return;
        foreach (var m in page.Items)
        {
            int index = movies.Rows.Add(m.Title, MovieCatalogView.LicenseLabel(m.LicenseStatus),
                MovieCatalogView.Period(m.LicenseStart, m.LicenseEnd));
            movies.Rows[index].Cells["license"].Style.ForeColor = MovieCatalogView.LicenseColor(m.LicenseStatus);
        }
    }

    private void StartCreate()
    {
        current = null;
        ClearErrors();
        grid.ClearSelection();
        movies.Rows.Clear();
        detailTitle.Text = "THÊM NHÀ PHÁT HÀNH";
        foreach (var box in new[] { name, contact, phone, email, note })
            box.Clear();
        delete.Visible = false;
        name.Focus();
    }

    private async Task SaveAsync()
    {
        ClearErrors();
        bool valid = true;
        if (string.IsNullOrWhiteSpace(name.Text))
        {
            AdminUi.SetError(errName, "Vui lòng nhập tên nhà phát hành.");
            valid = false;
        }
        if (phone.Text.Trim().Length > 0 && !AdminUi.IsValidPhone(phone.Text))
        {
            AdminUi.SetError(errPhone, "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
            valid = false;
        }
        if (email.Text.Trim().Length > 0 && !AdminUi.IsValidEmail(email.Text))
        {
            AdminUi.SetError(errEmail, "Email không đúng định dạng (vd: contact@domain.com).");
            valid = false;
        }
        if (!valid)
            return;
        var editing = current;
        if (editing is not null && editing.Name != name.Text.Trim() && editing.Movies > 0 &&
            !AdminUi.Confirm(FindForm(), $"Đổi tên \"{editing.Name}\" thành \"{name.Text.Trim()}\" trên {editing.Movies} phim?"))
            return;

        var input = new AdminDistributorInput(name.Text.Trim(), Blank(contact.Text), Blank(phone.Text), Blank(email.Text), Blank(note.Text));
        AdminDistributorRow? saved = null;
        if (!await RunAsync(async () => saved = editing is null
                ? await api.CreateDistributorAsync(input, CancellationToken.None)
                : await api.UpdateDistributorAsync(editing.Id, input, CancellationToken.None)) || saved is null)
            return;
        AdminUi.Info(FindForm(), editing is null ? $"Đã thêm nhà phát hành \"{saved.Name}\"." : $"Đã lưu \"{saved.Name}\".");
        current = null;
        await ReloadAsync(saved.Id);
    }

    private async Task DeleteAsync()
    {
        if (current is not { } row)
            return;
        if (!AdminUi.Confirm(FindForm(), $"Xóa nhà phát hành \"{row.Name}\"?"))
            return;
        if (!await RunAsync(() => api.DeleteDistributorAsync(row.Id, CancellationToken.None)))
            return;
        StartCreate();
        await ReloadAsync(null);
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
