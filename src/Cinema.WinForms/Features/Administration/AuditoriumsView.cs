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
internal sealed class AuditoriumsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly InternalManagerApiClient managerApi;
    private readonly DataGridView grid = AdminUi.Grid(("code", "Mã", 50), ("name", "Phòng", 90), ("screen", "Màn hình", 55),
        ("rows", "Hàng", 45), ("cols", "Cột", 45), ("seats", "Số ghế", 55), ("mix", "Thường / VIP / Đôi / Khóa", 120),
        ("status", "Trạng thái", 70));

    private readonly Label refreshStatus = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Margin = new Padding(8, 10, 0, 0) };

    internal AuditoriumsView(InternalAdminApiClient api, InternalManagerApiClient managerApi) : base("Quản lý phòng chiếu")
    {
        this.api = api;
        this.managerApi = managerApi;

        var card = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        var add = AdminUi.Sized(UiTheme.PrimaryButton("+ Thêm phòng"), 140);
        var edit = AdminUi.Sized(UiTheme.SecondaryButton("Sửa thông tin"), 125);
        var seatMap = AdminUi.Sized(UiTheme.SecondaryButton("Sơ đồ ghế"), 110);
        var remove = AdminUi.Sized(UiTheme.DangerOutlineButton("Xóa phòng"), 110);
        var refresh = AdminUi.Sized(UiTheme.SecondaryButton("Làm mới"), 95);
        toolbar.Controls.AddRange([add, edit, seatMap, remove, refresh, refreshStatus]);

        card.Controls.Add(grid);
        card.Controls.Add(toolbar);
        Body.Controls.Add(card);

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
            grid.Rows[index].Cells["status"].Style.ForeColor = r.IsActive ? UiTheme.Success : UiTheme.Amber;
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

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // AuditoriumsView
        // 
        Name = "AuditoriumsView";
        Size = new Size(1490, 605);
        ResumeLayout(false);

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

    /// <summary>
    /// Hộp thoại thêm phòng (đủ thông số sinh ghế) hoặc sửa phòng (tên, 3D, hoạt động/bảo trì, và kích thước nếu chưa có suất).
    /// Chỉ đóng khi máy chủ lưu thành công, nên nhập sai thì sửa tiếp ngay trên thông tin đã nhập.
    /// </summary>
    private sealed class AuditoriumDialog : Form
    {
        private readonly bool creating;
        private readonly TextBox code = new() { ReadOnly = true, BackColor = UiTheme.MainBg, TabStop = false };
        private readonly TextBox name = AdminUi.Text("Tên phòng", 100);
        private readonly CheckBox supports3D = new() { Text = "Hỗ trợ chiếu 3D", AutoSize = true };
        private readonly CheckBox isActive = new() { Text = "Đang hoạt động (bỏ tick = Bảo trì)", AutoSize = true, Checked = true };
        private readonly NumericUpDown rows = AdminUi.Number(1, 26);
        private readonly NumericUpDown columns = AdminUi.Number(1, 40);
        private readonly NumericUpDown vipFrom = AdminUi.Number(0, 26);
        private readonly NumericUpDown vipTo = AdminUi.Number(0, 26);
        private readonly NumericUpDown sweetboxRows = AdminUi.Number(0, 25);

        // Khoảng VIP người dùng muốn; ô nhập được thu theo số hàng nhưng tăng lại số hàng thì trở về khoảng này.
        private int wantedVipFrom = 4;
        private int wantedVipTo = 8;
        private bool fittingRows;

        internal AuditoriumDialog(ManagerAuditoriumRow? room, string suggestedCode, Func<AuditoriumDialog, Task> submit)
        {
            creating = room is null;
            code.Text = suggestedCode;
            Text = creating ? "Thêm phòng chiếu" : $"Sửa phòng {room!.Code}";
            Font = UiTheme.Body;
            BackColor = UiTheme.CardBg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(700, creating ? 430 : 310);
            Padding = new Padding(22, 18, 22, 16);

            var grid = AdminUi.FieldGrid();
            if (creating)
            {
                AdminUi.AddRow(grid, "Mã phòng", code, "tự sinh");
                AdminUi.AddRow(grid, "Tên phòng", name);
                name.Text = suggestedCode.Length > 1 ? "Phòng " + suggestedCode[1..] : "";
                AdminUi.AddRow(grid, "Số hàng", rows, "A, B, C… (tối đa 26)");
                AdminUi.AddRow(grid, "Số cột", columns, "tối đa 40");
                AdminUi.AddRow(grid, "VIP từ hàng", vipFrom, "0 = không có VIP");
                AdminUi.AddRow(grid, "VIP đến hàng", vipTo);
                AdminUi.AddRow(grid, "Số hàng ghế đôi ở cuối", sweetboxRows, "mỗi ghế đôi chiếm 2 cột");
                rows.Value = 10;
                columns.Value = 12;
                sweetboxRows.Value = 1;
                FitSpecialRows();
                rows.ValueChanged += (_, _) => FitSpecialRows();
                columns.ValueChanged += (_, _) => FitSpecialRows();
                sweetboxRows.ValueChanged += (_, _) => FitSpecialRows();
                vipFrom.ValueChanged += (_, _) =>
                {
                    if (fittingRows)
                        return;
                    wantedVipFrom = (int)vipFrom.Value;
                    FitSpecialRows();
                };
                vipTo.ValueChanged += (_, _) =>
                {
                    if (!fittingRows)
                        wantedVipTo = (int)vipTo.Value;
                };
            }
            else
            {
                AdminUi.AddRow(grid, "Tên phòng", name);
                name.Text = room!.Name;
                AdminUi.AddRow(grid, "Số hàng", rows, room.HasShowtimes ? "phòng đã có suất chiếu, không đổi được" : "ghế đôi vẫn nằm ở cuối phòng");
                AdminUi.AddRow(grid, "Số cột", columns, room.HasShowtimes ? null : "tối đa 40");
                rows.Value = room.Rows;
                columns.Value = room.Columns;
                rows.Enabled = columns.Enabled = !room.HasShowtimes;
                supports3D.Checked = room.Supports3D;
                isActive.Checked = room.IsActive;
            }
            var checks = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 6, 0, 0) };
            checks.Controls.Add(supports3D);
            if (!creating)
                checks.Controls.Add(isActive);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft };
            var ok = AdminUi.Sized(UiTheme.PrimaryButton(creating ? "Tạo phòng" : "Lưu"), 110);
            var cancel = AdminUi.Sized(UiTheme.SecondaryButton("Hủy"), 90);
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.AddRange([ok, cancel]);

            Controls.Add(checks);
            Controls.Add(grid);
            Controls.Add(buttons);
            AcceptButton = ok;
            CancelButton = cancel;

            bool saving = false;
            FormClosing += (_, e) => e.Cancel |= saving;
            ok.Click += async (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(name.Text))
                {
                    AdminUi.Info(this, "Cần nhập tên phòng.");
                    return;
                }
                saving = true;
                buttons.Enabled = false;
                bool saved = await ManagerUi.RunAsync(this, () => submit(this));
                saving = false;
                buttons.Enabled = true;
                if (saved)
                    DialogResult = DialogResult.OK;
            };
        }

        /// <summary>Giữ hàng ghế đôi và hàng VIP nằm gọn trong phòng: VIP luôn ở trước ghế đôi, "từ hàng" = 0 là không có VIP.</summary>
        private void FitSpecialRows()
        {
            if (fittingRows)
                return;
            fittingRows = true;
            sweetboxRows.Maximum = columns.Value < 2 ? 0 : rows.Value - 1;
            int last = (int)(rows.Value - sweetboxRows.Value);
            int from = wantedVipFrom <= last ? wantedVipFrom : 0;
            vipTo.Minimum = 0;
            vipFrom.Maximum = vipTo.Maximum = last;
            vipFrom.Value = from;
            vipTo.Value = from == 0 ? 0 : Math.Clamp(wantedVipTo, from, last);
            vipTo.Minimum = from;
            vipTo.Enabled = from > 0;
            fittingRows = false;
        }

        internal AdminAuditoriumInput CreateInput => new("", name.Text.Trim(), supports3D.Checked,
            (short)rows.Value, (short)columns.Value, (short)vipFrom.Value, (short)vipTo.Value, (short)sweetboxRows.Value);

        internal AdminAuditoriumUpdateInput UpdateInput => new(name.Text.Trim(), supports3D.Checked, isActive.Checked,
            (short)rows.Value, (short)columns.Value);
    }
}
