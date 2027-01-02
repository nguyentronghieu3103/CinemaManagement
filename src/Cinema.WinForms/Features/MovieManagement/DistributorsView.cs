using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.MovieManagement;

/// <summary>Nhà phát hành / chủ bản quyền: thêm, sửa (đổi tên cập nhật luôn các phim), xóa khi chưa gắn phim.</summary>
internal sealed partial class DistributorsView : ManagerView
{
    private readonly InternalManagerApiClient api;
    private ManagerDistributorRow[] rows = [];
    private ManagerDistributorRow? current;

    internal DistributorsView(InternalManagerApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = save;
        FormUi.DrawBorders(listCard, detailCard);

        FormUi.OnTypingPaused(search, () => { Render(current?.Id); return Task.CompletedTask; }, 250);
        add.Click += (_, _) => StartCreate();
        grid.CellClick += async (_, e) => { if (e.RowIndex >= 0) await ShowSelectedAsync(); };
        grid.KeyUp += async (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) await ShowSelectedAsync(); };
        phone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
        name.TextChanged += (_, _) => FormUi.SetError(errName, null);
        phone.TextChanged += (_, _) => FormUi.SetError(errPhone, null);
        email.TextChanged += (_, _) => FormUi.SetError(errEmail, null);
        save.Click += async (_, _) => await SaveAsync();
        delete.Click += async (_, _) => await DeleteAsync();
        StartCreate();
    }

    protected override Task LoadDataAsync() => ReloadAsync(null);

    private async Task ReloadAsync(int? selectId)
    {
        ManagerDistributorRow[]? result = null;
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
        foreach (var row in rows.Where(r => Matches(r, text)))
        {
            int index = grid.Rows.Add(row.Name, row.ContactName ?? "", row.Phone ?? "", row.Email ?? "", row.Movies,
                row.ApprovedMovies, row.LatestLicenseEnd?.ToString("dd/MM/yyyy") ?? "—");
            grid.Rows[index].Tag = row;
        }
        grid.ClearSelection();
        if (grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((ManagerDistributorRow)r.Tag!).Id == selectId) is { } match)
        {
            grid.CurrentCell = match.Cells[0];
            match.Selected = true;
        }
    }

    private static bool Matches(ManagerDistributorRow row, string text) =>
        text.Length == 0 || row.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
        (row.ContactName?.Contains(text, StringComparison.CurrentCultureIgnoreCase) ?? false);

    private void ClearErrors()
    {
        FormUi.SetError(errName, null);
        FormUi.SetError(errPhone, null);
        FormUi.SetError(errEmail, null);
    }

    private async Task ShowSelectedAsync()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not ManagerDistributorRow row)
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

        ManagerMoviePage? page = null;
        if (row.Movies == 0 ||
            !await RunAsync(async () => page = await api.GetMoviesAsync(null, null, row.Name, null, 1, 100, CancellationToken.None)) ||
            page is null || current?.Id != row.Id)
            return;
        foreach (var m in page.Items)
        {
            int index = movies.Rows.Add(m.Title, MovieCatalogView.LicenseLabel(m.LicenseStatus),
                MovieCatalogView.Period(m.LicenseStart, m.LicenseEnd));
            movies.Rows[index].Cells[colMoviesLicense.Index].Style.ForeColor = MovieCatalogView.LicenseColor(m.LicenseStatus);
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
            FormUi.SetError(errName, "Vui lòng nhập tên nhà phát hành.");
            valid = false;
        }
        if (phone.Text.Trim().Length > 0 && !FormUi.IsValidPhone(phone.Text))
        {
            FormUi.SetError(errPhone, "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
            valid = false;
        }
        if (email.Text.Trim().Length > 0 && !FormUi.IsValidEmail(email.Text))
        {
            FormUi.SetError(errEmail, "Email không đúng định dạng (vd: contact@domain.com).");
            valid = false;
        }
        if (!valid)
            return;
        var editing = current;
        if (editing is not null && editing.Name != name.Text.Trim() && editing.Movies > 0 &&
            !FormUi.Confirm(FindForm(), $"Đổi tên \"{editing.Name}\" thành \"{name.Text.Trim()}\" trên {editing.Movies} phim?"))
            return;

        var input = new ManagerDistributorInput(name.Text.Trim(), Blank(contact.Text), Blank(phone.Text), Blank(email.Text), Blank(note.Text));
        ManagerDistributorRow? saved = null;
        if (!await RunAsync(async () => saved = editing is null
                ? await api.CreateDistributorAsync(input, CancellationToken.None)
                : await api.UpdateDistributorAsync(editing.Id, input, CancellationToken.None)) || saved is null)
            return;
        FormUi.Info(FindForm(), editing is null ? $"Đã thêm nhà phát hành \"{saved.Name}\"." : $"Đã lưu \"{saved.Name}\".");
        // Giữ đúng dòng vừa lưu: nếu không, lần lưu kế tiếp sẽ thêm một nhà phát hành mới.
        current = saved;
        if (!Matches(saved, search.Text.Trim()))
            search.Clear();
        await ReloadAsync(saved.Id);
    }

    private async Task DeleteAsync()
    {
        if (current is not { } row)
            return;
        if (!FormUi.Confirm(FindForm(), $"Xóa nhà phát hành \"{row.Name}\"?"))
            return;
        if (!await RunAsync(() => api.DeleteDistributorAsync(row.Id, CancellationToken.None)))
            return;
        StartCreate();
        await ReloadAsync(null);
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
