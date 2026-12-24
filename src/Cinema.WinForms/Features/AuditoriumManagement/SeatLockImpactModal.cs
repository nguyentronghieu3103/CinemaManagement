using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.AuditoriumManagement;

/// <summary>Ghế sắp khóa đã có người mua: cho xem các vé bị ảnh hưởng trước khi khóa và tạo khoản hoàn.</summary>
internal sealed class SeatLockImpactModal : Form
{
    private readonly TextBox reason = new() { MaxLength = 200, PlaceholderText = "Ví dụ: ghế gãy tay vịn, chờ sửa" };

    internal SeatLockImpactModal(IReadOnlyList<ManagerSeatLockImpact> impact, bool canReview = true)
    {
        var refunds = impact.Where(order => order.SkipReason is null).ToArray();
        Text = "Ghế đã có người mua";
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        // Không còn ai duyệt thì chỉ cảnh báo, vẫn cho khóa ghế.
        int warningHeight = canReview || refunds.Length == 0 ? 0 : 52;
        ClientSize = new Size(920, 470 + warningHeight);

        var note = new Label
        {
            Bounds = new Rectangle(20, 14, 880, 44),
            Text = refunds.Length == 0
                ? "Các ghế sắp khóa có vé dưới đây, nhưng không cần tạo thêm khoản hoàn nào."
                : $"Khóa ghế sẽ tạo khoản hoàn 100% cho {refunds.Length} hóa đơn, tổng {ManagerUi.Money(refunds.Sum(order => order.RefundAmount))}. " +
                  "Mỗi hóa đơn được hoàn toàn bộ, kể cả các ghế khác và bắp nước mua chung."
        };
        var grid = UiTheme.Grid();
        grid.SetBounds(20, 62, 880, 290);
        foreach (var (header, weight) in new[] { ("Suất", 85), ("Phim", 120), ("Ghế", 50), ("Mã vé", 120), ("Khách", 120), ("Tiền hoàn", 70), ("Xử lý", 110) })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, FillWeight = weight });
        foreach (var order in impact)
        {
            int index = grid.Rows.Add($"{order.StartsAt:HH:mm dd/MM}", order.Movie, order.Seats, order.Tickets,
                order.Customer ?? "Khách lẻ", order.SkipReason is null ? ManagerUi.Money(order.RefundAmount) : "—",
                order.SkipReason ?? "Hoàn 100%");
            foreach (DataGridViewCell cell in grid.Rows[index].Cells)
                cell.ToolTipText = cell.Value?.ToString();
        }

        var reasonLabel = new Label { Text = "Lý do khóa:", AutoSize = true, Location = new Point(20, 370), Visible = refunds.Length > 0 };
        reason.SetBounds(120, 366, 780, 26);
        reason.Visible = refunds.Length > 0;
        var confirm = refunds.Length > 0 ? UiTheme.DangerOutlineButton("Khóa ghế và hoàn tiền") : UiTheme.PrimaryButton("Khóa ghế");
        var warning = new Label
        {
            Bounds = new Rectangle(20, 402, 880, 44), Text = "⚠ " + ManagerUi.NoRefundReviewer, Visible = warningHeight > 0,
            Padding = new Padding(10, 4, 10, 4), TextAlign = ContentAlignment.MiddleLeft,
            BackColor = ColorTranslator.FromHtml("#FEF3C7"), ForeColor = ColorTranslator.FromHtml("#92400E")
        };
        confirm.SetBounds(550, 416 + warningHeight, 200, 36);
        confirm.Enabled = refunds.Length == 0;
        confirm.DialogResult = DialogResult.OK;
        reason.TextChanged += (_, _) => confirm.Enabled = reason.Text.Trim().Length > 0;
        var back = UiTheme.SecondaryButton("Hủy thao tác");
        back.SetBounds(760, 416 + warningHeight, 140, 36);
        back.DialogResult = DialogResult.Cancel;
        CancelButton = back;
        Controls.AddRange([note, grid, reasonLabel, reason, warning, confirm, back]);
    }

    internal string Reason => reason.Text.Trim();
}
