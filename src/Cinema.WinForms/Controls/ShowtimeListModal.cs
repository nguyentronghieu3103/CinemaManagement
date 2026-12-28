using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Controls;

/// <summary>Bảng suất chỉ để xem cho Admin: suất nào đang vướng, đã bán bao nhiêu vé, phải hoàn bao nhiêu. Việc hủy do Quản lý làm.</summary>
internal sealed partial class ShowtimeListModal : Form
{
    internal ShowtimeListModal(string title, string message, IReadOnlyList<ManagerUpcomingShowtime> showtimes)
    {
        InitializeComponent();
        Text = title;
        note.Text = message;
        foreach (var row in showtimes)
        {
            int index = grid.Rows.Add(row.Code, $"{row.StartsAt:HH:mm dd/MM/yyyy}", row.Movie, row.Auditorium,
                ManagerShowtimeStatus.Display(row.SalesStatus), row.SoldTickets, row.PaidOrders, ManagerUi.Money(row.PaidAmount));
            foreach (DataGridViewCell cell in grid.Rows[index].Cells)
                cell.ToolTipText = cell.Value?.ToString();
        }
        summary.Text = $"{showtimes.Count} suất · {showtimes.Sum(row => row.SoldTickets)} vé đã bán · nếu hủy hết phải hoàn " +
            $"{showtimes.Sum(row => row.PaidOrders)} hóa đơn, tổng {ManagerUi.Money(showtimes.Sum(row => row.PaidAmount))}";
    }
}
