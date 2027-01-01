using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Đơn, vé, suất đứng sau con số của một hạng mục kiểm tra. Với vé ở suất đã hủy thì có thêm nút tạo khoản hoàn còn thiếu;
/// tạo xong trả về DialogResult.OK để màn hình bảo trì kiểm tra lại.
/// </summary>
internal sealed partial class IntegrityDetailModal : Form
{
    private readonly InternalAdminApiClient api;
    private readonly AdminIntegrityDetails details;
    private bool busy;

    internal IntegrityDetailModal(InternalAdminApiClient api, AdminIntegrityCheck item, AdminIntegrityDetails details)
    {
        InitializeComponent();
        this.api = api;
        this.details = details;
        Text = item.Name;
        note.Text = $"{item.Name}: {details.Total}" +
            (details.Total > details.Items.Count ? $" (hiện {details.Items.Count} dòng đầu)" : "");
        bool showOrders = details.Items.Any(row => row.OrderCode is not null);
        bool showTickets = details.Items.Any(row => row.TicketCode is not null);
        colOrder.Visible = colCustomer.Visible = showOrders;
        colTicket.Visible = showTickets;
        foreach (var row in details.Items)
        {
            int index = grid.Rows.Add(row.OrderCode ?? "—", row.TicketCode ?? "—", row.Showtime ?? "—", row.Customer ?? "Khách lẻ", row.Note);
            foreach (DataGridViewCell cell in grid.Rows[index].Cells)
                cell.ToolTipText = cell.Value?.ToString();
        }
        grid.ClearSelection();
        refund.Visible = item.Key == "tickets_on_cancelled_showtimes" && details.Total > 0;

        refund.Click += async (_, _) => await CreateRefundsAsync();
        FormClosing += (_, e) => e.Cancel = busy && e.CloseReason == CloseReason.UserClosing;
    }

    private async Task CreateRefundsAsync()
    {
        if (busy)
            return;
        SetBusy(true);
        bool canReview = true;
        AdminMissingRefundResult? result = null;
        bool saved = await ManagerUi.RunAsync(this, async () => canReview = await api.HasOtherRefundReviewerAsync(CancellationToken.None)) &&
            AdminUi.Confirm(this, $"Tạo khoản hoàn 100% cho các hóa đơn của {details.Total} vé này?\n\n" +
                "Hóa đơn đã có khoản hoàn thì không tạo thêm. " +
                (canReview ? "Quản lý hoặc Admin khác sẽ duyệt." : "\n\n⚠ " + ManagerUi.NoRefundReviewer)) &&
            await ManagerUi.RunAsync(this, async () => result = await api.CreateMissingRefundsAsync(CancellationToken.None));
        SetBusy(false);
        if (!saved || result is null || IsDisposed)
            return;
        AdminUi.Info(this, result.Refunds == 0
            ? "Các hóa đơn này đã có khoản hoàn, không cần tạo thêm."
            : $"Đã tạo {result.Refunds} khoản hoàn, tổng {ManagerUi.Money(result.Amount)}. " +
              (canReview ? "Quản lý hoặc Admin khác cần duyệt các khoản này." : ManagerUi.NoRefundReviewer));
        DialogResult = DialogResult.OK;
    }

    private void SetBusy(bool value)
    {
        busy = value;
        refund.Enabled = close.Enabled = !value;
        UseWaitCursor = value;
    }

    private void grid_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {

    }
}
