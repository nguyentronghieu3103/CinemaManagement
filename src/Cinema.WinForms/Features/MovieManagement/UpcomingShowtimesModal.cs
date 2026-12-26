using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.MovieManagement;

/// <summary>Các suất sắp chiếu của một phim: chọn nhiều suất, nhập một lý do rồi hủy để có thể ngừng chiếu sớm.</summary>
internal sealed class UpcomingShowtimesModal : Form
{
    private readonly InternalManagerApiClient api;
    private readonly ManagerMovieRow movie;
    private readonly CancellationTokenSource lifetime = new();
    private readonly DataGridView grid = UiTheme.Grid();
    private readonly DataGridViewCheckBoxColumn colPick = new() { HeaderText = "Chọn", FillWeight = 45 };
    private readonly CheckBox pickAll = new() { Text = "Chọn tất cả", AutoSize = true };
    private readonly TextBox reason = new() { MaxLength = 400, PlaceholderText = "Ví dụ: phim ít khách, ngừng chiếu sớm" };
    private readonly Label summary = new() { AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Button cancelShows = UiTheme.DangerOutlineButton("Hủy suất đã chọn");
    private readonly Button close = UiTheme.SecondaryButton("Đóng");
    private bool busy;
    private bool updating;

    internal UpcomingShowtimesModal(InternalManagerApiClient api, ManagerMovieRow movie)
    {
        this.api = api;
        this.movie = movie;
        Text = $"Suất còn lại - {movie.Title}";
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(820, 560);

        pickAll.Location = new Point(20, 16);
        grid.SetBounds(20, 46, 780, 370);
        grid.ReadOnly = false;
        grid.Columns.Add(colPick);
        foreach (var (header, weight) in new[] { ("Mã", 60), ("Ngày giờ", 105), ("Phòng", 135), ("Trạng thái", 70), ("Vé đã bán", 65), ("Hóa đơn", 60), ("Tiền hoàn", 75) })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, FillWeight = weight, ReadOnly = true });
        summary.SetBounds(20, 424, 780, 24);
        var reasonLabel = new Label { Text = "Lý do hủy:", AutoSize = true, Location = new Point(20, 460) };
        reason.SetBounds(110, 456, 690, 26);
        close.SetBounds(700, 506, 100, 36);
        cancelShows.SetBounds(530, 506, 160, 36);
        CancelButton = close;
        close.DialogResult = DialogResult.Cancel;
        Controls.AddRange([pickAll, grid, summary, reasonLabel, reason, cancelShows, close]);

        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty)
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        grid.CellValueChanged += (_, e) => { if (e.ColumnIndex == colPick.Index) UpdateSummary(); };
        pickAll.CheckedChanged += (_, _) =>
        {
            if (updating)
                return;
            updating = true;
            foreach (DataGridViewRow row in grid.Rows)
                row.Cells[colPick.Index].Value = pickAll.Checked;
            grid.RefreshEdit();
            updating = false;
            UpdateSummary();
        };
        reason.TextChanged += (_, _) => UpdateSummary();
        cancelShows.Click += async (_, _) => await CancelSelectedAsync();
        Load += async (_, _) => await LoadAsync();
        FormClosing += (_, e) => e.Cancel = busy && e.CloseReason == CloseReason.UserClosing;
        FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        UpdateSummary();
    }

    private ManagerUpcomingShowtime[] Picked => grid.Rows.Cast<DataGridViewRow>()
        .Where(row => row.Cells[colPick.Index].Value is true).Select(row => (ManagerUpcomingShowtime)row.Tag!).ToArray();

    private Task<bool> LoadAsync() => ManagerUi.RunAsync(this, async () =>
    {
        var rows = await api.GetUpcomingShowtimesAsync(movie.Id, lifetime.Token);
        updating = true;
        grid.Rows.Clear();
        foreach (var row in rows)
        {
            int index = grid.Rows.Add(false, row.Code, $"{row.StartsAt:HH:mm dd/MM}", row.Auditorium,
                ManagerShowtimeStatus.Display(row.SalesStatus), row.SoldTickets, row.PaidOrders, ManagerUi.Money(row.PaidAmount));
            grid.Rows[index].Tag = row;
        }
        pickAll.Checked = false;
        updating = false;
        UpdateSummary();
    }, "Chưa tải được các suất của phim.");

    private void UpdateSummary()
    {
        if (updating || busy)
            return;
        var picked = Picked;
        updating = true;
        pickAll.Checked = picked.Length > 0 && picked.Length == grid.Rows.Count;
        updating = false;
        summary.Text = grid.Rows.Count == 0 ? "Phim không còn suất sắp chiếu."
            : picked.Length == 0 ? $"Phim còn {grid.Rows.Count} suất. Hủy hết các suất này thì mới ngừng chiếu sớm được."
            : $"Đã chọn {picked.Length}/{grid.Rows.Count} suất · phải hoàn {picked.Sum(row => row.PaidOrders)} hóa đơn, " +
              $"tổng {ManagerUi.Money(picked.Sum(row => row.PaidAmount))}";
        cancelShows.Enabled = picked.Length > 0 && reason.Text.Trim().Length > 0;
    }

    private async Task CancelSelectedAsync()
    {
        var picked = Picked;
        string text = reason.Text.Trim();
        if (busy || picked.Length == 0 || text.Length == 0)
            return;
        int orders = picked.Sum(row => row.PaidOrders);
        bool canReview = true;
        if (orders > 0)
        {
            SetBusy(true);
            bool ok = await ManagerUi.RunAsync(this, async () => canReview = await api.HasOtherRefundReviewerAsync(lifetime.Token));
            SetBusy(false);
            if (!ok || IsDisposed)
                return;
        }
        if (MessageBox.Show(this, $"Hủy {picked.Length} suất của phim \"{movie.Title}\"?\n\n" +
                (orders == 0 ? "Các suất này chưa có hóa đơn nào phải hoàn."
                    : $"Hệ thống sẽ tạo khoản hoàn 100% cho {orders} hóa đơn, tổng {ManagerUi.Money(picked.Sum(row => row.PaidAmount))}. " +
                      (canReview ? "Quản lý khác hoặc Admin cần duyệt các khoản này." : "\n\n⚠ " + ManagerUi.NoRefundReviewer)) + "\n\nSuất đã hủy không mở lại được.",
                "Hủy nhiều suất", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        SetBusy(true);
        int done = 0;
        var failed = new List<string>();
        try
        {
            // Mỗi suất là một giao dịch riêng: suất lỗi không làm hỏng các suất đã hủy.
            foreach (var row in picked)
            {
                summary.Text = $"Đang hủy {done + failed.Count + 1}/{picked.Length} suất…";
                try
                {
                    await api.UpdateShowtimeStatusAsync(row.Id, ManagerShowtimeStatus.Cancelled, lifetime.Token, text);
                    done++;
                }
                catch (PosPaymentApiException ex)
                {
                    failed.Add($"{row.Code}: {ex.Message}");
                }
                catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
                {
                    failed.Add("Mất kết nối máy chủ, đã dừng lại. Các suất còn trong danh sách là chưa hủy.");
                    break;
                }
            }
        }
        finally
        {
            SetBusy(false);
        }
        if (IsDisposed)
            return;
        if (failed.Count > 0)
            MessageBox.Show(this, $"Đã hủy {done}/{picked.Length} suất. Chưa hủy được:\n" + string.Join("\n", failed.Take(8)) +
                (failed.Count > 8 ? $"\n… và {failed.Count - 8} suất khác" : ""), "Hủy nhiều suất",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (await LoadAsync() && grid.Rows.Count == 0)
        {
            MessageBox.Show(this, movie.ReleaseStatus == ManagerMovieStatus.Stopped
                    ? "Phim không còn suất sắp chiếu."
                    : "Phim không còn suất sắp chiếu. Bấm \"Ngừng chiếu sớm\" ở danh sách phim nếu muốn ngừng chiếu.",
                "Hủy nhiều suất", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }

    private void SetBusy(bool value)
    {
        busy = value;
        grid.Enabled = pickAll.Enabled = reason.Enabled = close.Enabled = !value;
        cancelShows.Enabled = !value;
        UseWaitCursor = value;
    }
}
