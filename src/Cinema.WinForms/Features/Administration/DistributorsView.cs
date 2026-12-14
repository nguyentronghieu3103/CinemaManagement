using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Nhà phát hành / chủ bản quyền. CSDL chưa có bảng riêng nên danh sách được gom từ tên nhà phát hành trên từng phim:
/// gán nhà phát hành ở mục Cấp phép của Danh mục phim, đổi tên/gộp ở đây.
/// </summary>
internal sealed class DistributorsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly DataGridView grid = AdminUi.Grid(("name", "Nhà phát hành", 160), ("movies", "Số phim", 50),
        ("approved", "Đang cho phép chiếu", 70), ("latest", "Bản quyền xa nhất đến", 80));
    private readonly DataGridView movies = AdminUi.Grid(("title", "Phim", 150), ("license", "Cấp phép", 80), ("period", "Bản quyền", 110));
    private readonly Label selectedName = new() { AutoSize = true, Font = UiTheme.H3, ForeColor = UiTheme.TextMain, Text = "—" };
    private readonly TextBox newName = AdminUi.Text("Tên mới (trùng tên khác = gộp)", 160);
    private readonly Button rename = UiTheme.PrimaryButton("Đổi tên / gộp");

    internal DistributorsView(InternalAdminApiClient api) : base("Nhà phát hành")
    {
        this.api = api;
        SaveShortcut = rename;

        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        var refresh = AdminUi.Sized(UiTheme.SecondaryButton("Làm mới"), 90);
        toolbar.Controls.Add(refresh);
        list.Controls.Add(grid);
        list.Controls.Add(toolbar);
        list.Controls.Add(AdminUi.Note(
            "Nhà phát hành được tạo khi gán cho phim ở mục Danh mục phim → Cấp phép bản quyền. " +
            "Đổi tên sẽ cập nhật mọi phim đang dùng tên cũ; đặt trùng tên một nhà phát hành khác để gộp hai mục."));

        var detail = AdminUi.Card("Thông tin nhà phát hành", DockStyle.Right, 380);
        var fields = AdminUi.FieldStack();
        AdminUi.AddField(fields, "Đang chọn", selectedName);
        AdminUi.AddField(fields, "Tên mới", newName);
        AdminUi.AddButton(fields, rename);
        fields.Controls.Add(AdminUi.Section("Phim của nhà phát hành"));
        movies.Dock = DockStyle.Fill;
        detail.Controls.Add(movies);
        detail.Controls.Add(fields);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Gap(DockStyle.Right));
        Body.Controls.Add(detail);

        refresh.Click += async (_, _) => await ReloadAsync();
        grid.CellClick += async (_, e) => { if (e.RowIndex >= 0) await ShowSelectedAsync(); };
        grid.KeyUp += async (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) await ShowSelectedAsync(); };
        rename.Click += async (_, _) => await RenameAsync();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private async Task ReloadAsync(string? select = null)
    {
        AdminDistributorRow[]? rows = null;
        if (!await RunAsync(async () => rows = await api.GetDistributorsAsync(CancellationToken.None)) || rows is null)
            return;
        grid.Rows.Clear();
        foreach (var row in rows)
        {
            int index = grid.Rows.Add(row.Name, row.Movies, row.ApprovedMovies, row.LatestLicenseEnd?.ToString("dd/MM/yyyy") ?? "—");
            grid.Rows[index].Tag = row;
        }
        grid.ClearSelection();
        var target = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((AdminDistributorRow)r.Tag!).Name == select)
                     ?? (grid.Rows.Count > 0 ? grid.Rows[0] : null);
        if (target is null)
        {
            selectedName.Text = "—";
            movies.Rows.Clear();
            rename.Enabled = false;
            return;
        }
        grid.CurrentCell = target.Cells[0];
        target.Selected = true;
        await ShowSelectedAsync();
    }

    private async Task ShowSelectedAsync()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminDistributorRow row)
            return;
        selectedName.Text = row.Name;
        newName.Text = row.Name;
        rename.Enabled = true;
        AdminMoviePage? page = null;
        if (!await RunAsync(async () => page = await api.GetMoviesAsync(null, null, row.Name, 1, 100, CancellationToken.None)) || page is null)
            return;
        movies.Rows.Clear();
        foreach (var m in page.Items)
        {
            int index = movies.Rows.Add(m.Title, MovieCatalogView.LicenseLabel(m.LicenseStatus),
                MovieCatalogView.Period(m.LicenseStart, m.LicenseEnd));
            movies.Rows[index].Cells["license"].Style.ForeColor = MovieCatalogView.LicenseColor(m.LicenseStatus);
        }
    }

    private async Task RenameAsync()
    {
        string oldName = selectedName.Text;
        string name = newName.Text.Trim();
        if (oldName == "—" || name.Length == 0 || name == oldName)
            return;
        bool merge = grid.Rows.Cast<DataGridViewRow>().Any(r => ((AdminDistributorRow)r.Tag!).Name == name);
        string question = merge
            ? $"\"{name}\" đã tồn tại. Gộp toàn bộ phim của \"{oldName}\" vào \"{name}\"?"
            : $"Đổi tên \"{oldName}\" thành \"{name}\" trên mọi phim?";
        if (!AdminUi.Confirm(FindForm(), question))
            return;
        int changed = 0;
        if (!await RunAsync(async () => changed = await api.RenameDistributorAsync(new AdminDistributorRenameInput(oldName, name), CancellationToken.None)))
            return;
        AdminUi.Info(FindForm(), $"Đã cập nhật {changed} phim.");
        await ReloadAsync(name);
    }
}
