using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.AuditoriumManagement;

/// <summary>Ghế sắp khóa đã có người mua: cho xem các vé bị ảnh hưởng trước khi khóa và tạo khoản hoàn.</summary>
internal sealed partial class SeatLockImpactModal : Form
{
    internal SeatLockImpactModal(IReadOnlyList<ManagerSeatLockImpact> impact, bool canReview = true)
    {
        InitializeComponent();
        var refunds = impact.Where(order => order.SkipReason is null).ToArray();
        note.Text = refunds.Length == 0
            ? "Các ghế sắp khóa có vé dưới đây, nhưng không cần tạo thêm khoản hoàn nào."
            : $"Khóa ghế sẽ tạo khoản hoàn 100% cho {refunds.Length} hóa đơn, tổng {ManagerUi.Money(refunds.Sum(order => order.RefundAmount))}. " +
              "Mỗi hóa đơn được hoàn toàn bộ, kể cả các ghế khác và bắp nước mua chung.";
        foreach (var order in impact)
        {
            int index = grid.Rows.Add($"{order.StartsAt:HH:mm dd/MM}", order.Movie, order.Seats, order.Tickets,
                order.Customer ?? "Khách lẻ", order.SkipReason is null ? ManagerUi.Money(order.RefundAmount) : "—",
                order.SkipReason ?? "Hoàn 100%");
            foreach (DataGridViewCell cell in grid.Rows[index].Cells)
                cell.ToolTipText = cell.Value?.ToString();
        }

        lblReason.Visible = reason.Visible = refunds.Length > 0;
        warning.Text = "⚠ " + ManagerUi.NoRefundReviewer;
        // Không còn ai duyệt thì chỉ cảnh báo, vẫn cho khóa ghế.
        bool showWarning = !canReview && refunds.Length > 0;
        warning.Visible = showWarning;
        if (!showWarning)
        {
            // Không có cảnh báo: thu lại phần trống dành cho dòng đó.
            const int warningHeight = 52;
            confirm.Top -= warningHeight;
            back.Top -= warningHeight;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height - warningHeight);
        }
        if (refunds.Length == 0)
        {
            confirm.Text = "Khóa ghế";
            confirm.BackColor = UiTheme.Primary;
            confirm.ForeColor = Color.White;
            confirm.FlatAppearance.BorderSize = 0;
        }
        confirm.Enabled = refunds.Length == 0;
        reason.TextChanged += (_, _) => confirm.Enabled = reason.Text.Trim().Length > 0;
    }

    internal string Reason => reason.Text.Trim();
}
