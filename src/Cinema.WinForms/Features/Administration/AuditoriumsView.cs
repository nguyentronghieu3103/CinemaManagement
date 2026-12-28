using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.AuditoriumManagement;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Quản lý phòng chiếu: tạo phòng (sinh ghế tự động), đổi tên / 3D / bảo trì, xóa phòng chưa từng có suất,
/// và sửa sơ đồ ghế (dùng lại SeatMapModal của Quản lý).
/// </summary>
internal sealed partial class AuditoriumsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly InternalManagerApiClient managerApi;

    internal AuditoriumsView(InternalAdminApiClient api, InternalManagerApiClient managerApi)
    {
        InitializeComponent();
        this.api = api;
        this.managerApi = managerApi;
        AdminUi.DrawBorders(listCard);

        add.Click += async (_, _) => await CreateAsync();
        edit.Click += async (_, _) => await EditAsync();
        seatMap.Click += async (_, _) => await OpenSeatMapAsync();
        grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await OpenSeatMapAsync(); };
        remove.Click += async (_, _) => await DeleteAsync();
        refresh.Click += async (_, _) => await ReloadAsync();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private ManagerAuditoriumRow? Selected =>
        grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as ManagerAuditoriumRow : null;

    private async Task ReloadAsync(int? selectId = null)
    {
        ManagerAuditoriumRow[]? rooms = null;
        if (!await RunAsync(async () => rooms = await api.GetAuditoriumsAsync(CancellationToken.None)) || rooms is null)
            return;

        grid.Rows.Clear();
        foreach (var r in rooms)
        {
            int index = grid.Rows.Add(r.Code, r.Name, r.ScreenType, r.Rows, r.Columns, r.Seats,
                $"{r.Standard} / {r.Vip} / {r.Sweetbox} / {r.Locked}", r.IsActive ? "Hoạt động" : "Bảo trì");
            grid.Rows[index].Tag = r;
            grid.Rows[index].Cells[colStatus.Index].Style.ForeColor = r.IsActive ? UiTheme.Success : UiTheme.Amber;
        }
        refreshStatus.Text = $"Đã cập nhật lúc {DateTime.Now:HH:mm:ss} ({rooms.Length} phòng)";
        if (selectId is { } id && grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => ((ManagerAuditoriumRow)row.Tag!).Id == id) is { } match)
        {
            grid.ClearSelection();
            grid.CurrentCell = match.Cells[0];
            match.Selected = true;
        }
    }

    private async Task CreateAsync()
    {
        string code = "";
        if (!await RunAsync(async () => code = await api.GetNextAuditoriumCodeAsync(CancellationToken.None)))
            return;
        ManagerAuditoriumRow? created = null;
        using var dialog = new AuditoriumDialog(null, code,
            async form => created = await api.CreateAuditoriumAsync(form.CreateInput, CancellationToken.None));
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || created is null)
            return;
        AdminUi.Info(FindForm(), $"Đã tạo phòng {created.Name} với {created.Seats} ghế. Có thể chỉnh từng ghế ở \"Sơ đồ ghế\".");
        await ReloadAsync(created.Id);
    }

    private async Task EditAsync()
    {
        if (Selected is not { } room)
        {
            AdminUi.Info(FindForm(), "Chọn một phòng chiếu trước.");
            return;
        }
        using var dialog = new AuditoriumDialog(room, room.Code,
            form => api.UpdateAuditoriumAsync(room.Id, form.UpdateInput, CancellationToken.None));
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync(room.Id);
    }

    private async Task OpenSeatMapAsync()
    {
        if (Selected is not { } room)
        {
            AdminUi.Info(FindForm(), "Chọn một phòng chiếu trước.");
            return;
        }
        using (var modal = new SeatMapModal(managerApi, room.Id, room.Name))
            modal.ShowDialog(FindForm());
        await ReloadAsync(room.Id);
    }

    private async Task DeleteAsync()
    {
        if (Selected is not { } room)
        {
            AdminUi.Info(FindForm(), "Chọn một phòng chiếu trước.");
            return;
        }
        if (!AdminUi.Confirm(FindForm(), $"Xóa hẳn phòng {room.Name} cùng {room.Seats} ghế? Thao tác không hoàn tác được."))
            return;
        if (await RunAsync(() => api.DeleteAuditoriumAsync(room.Id, CancellationToken.None)))
            await ReloadAsync();
    }
}
