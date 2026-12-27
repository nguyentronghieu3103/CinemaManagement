using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Controls;

/// <summary>Bảng suất chỉ để xem cho Admin: suất nào đang vướng, đã bán bao nhiêu vé, phải hoàn bao nhiêu. Việc hủy do Quản lý làm.</summary>
internal sealed class ShowtimeListModal : Form
{
    internal ShowtimeListModal(string title, string message, IReadOnlyList<ManagerUpcomingShowtime> showtimes)
    {
        Text = title;
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(900, 500);

        var note = new Label
        {
            Bounds = new Rectangle(20, 12, 860, 44), Text = message, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
        };
        var grid = UiTheme.Grid();
        grid.SetBounds(20, 60, 860, 340);
        foreach (var (header, weight) in new[] { ("Mã", 55), ("Ngày giờ", 105), ("Phim", 150), ("Phòng", 105), ("Trạng thái", 80), ("Vé đã bán", 65), ("Hóa đơn", 60), ("Tiền hoàn", 80) })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, FillWeight = weight });
        foreach (var row in showtimes)
        {
            int index = grid.Rows.Add(row.Code, $"{row.StartsAt:HH:mm dd/MM/yyyy}", row.Movie, row.Auditorium,
                ManagerShowtimeStatus.Display(row.SalesStatus), row.SoldTickets, row.PaidOrders, ManagerUi.Money(row.PaidAmount));
            foreach (DataGridViewCell cell in grid.Rows[index].Cells)
                cell.ToolTipText = cell.Value?.ToString();
        }
        var summary = new Label
        {
            Bounds = new Rectangle(20, 408, 860, 26), TextAlign = ContentAlignment.MiddleLeft, ForeColor = UiTheme.TextMuted,
            Text = $"{showtimes.Count} suất · {showtimes.Sum(row => row.SoldTickets)} vé đã bán · nếu hủy hết phải hoàn " +
                $"{showtimes.Sum(row => row.PaidOrders)} hóa đơn, tổng {ManagerUi.Money(showtimes.Sum(row => row.PaidAmount))}"
        };
        var close = UiTheme.SecondaryButton("Đóng");
        close.SetBounds(780, 448, 100, 36);
        close.DialogResult = DialogResult.Cancel;
        CancelButton = close;
        Controls.AddRange([note, grid, summary, close]);
    }
}
