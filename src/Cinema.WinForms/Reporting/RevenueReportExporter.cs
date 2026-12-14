using System.Drawing.Printing;
using System.Globalization;
using System.Text;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Reporting;

/// <summary>
/// Xuất báo cáo doanh thu lấy từ API Quản lý.
/// - Excel: file CSV UTF-8 (Excel mở trực tiếp). Muốn ra .xlsx thật cần thêm gói ClosedXML.
/// - PDF: xem trước bản in rồi chọn máy in "Microsoft Print to PDF". Muốn ghi PDF trực tiếp cần QuestPDF.
/// </summary>
internal static class RevenueReportExporter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    internal static async Task SaveCsvAsync(ManagerRevenueReport report, string path, CancellationToken ct)
    {
        var csv = new StringBuilder();
        csv.AppendLine($"BÁO CÁO DOANH THU;{report.From:dd/MM/yyyy} - {report.To:dd/MM/yyyy}");
        csv.AppendLine($"Lập lúc;{report.GeneratedAt:dd/MM/yyyy HH:mm}");
        csv.AppendLine();
        csv.AppendLine("Ngày;Số đơn;Số vé;Doanh thu vé;Doanh thu bắp nước;Tổng doanh thu");
        foreach (var day in report.Days)
            csv.AppendLine(string.Join(';', day.Date.ToString("dd/MM/yyyy", Invariant), day.Orders, day.Tickets,
                Plain(day.TicketRevenue), Plain(day.ConcessionRevenue), Plain(day.Total)));
        csv.AppendLine(string.Join(';', "TỔNG", report.Orders, report.Tickets, Plain(report.TicketRevenue),
            Plain(report.ConcessionRevenue), Plain(report.Total)));
        csv.AppendLine();
        csv.AppendLine("Phim;Số vé;Doanh thu vé;Tỷ trọng (%)");
        foreach (var movie in report.Movies)
            csv.AppendLine(string.Join(';', Quote(movie.Title), movie.Tickets, Plain(movie.Revenue),
                (movie.Share * 100).ToString("0.0", Invariant)));

        // BOM UTF-8 để Excel hiển thị đúng tiếng Việt; dấu ; để Excel (vùng VN) tách cột.
        await File.WriteAllTextAsync(path, csv.ToString(), new UTF8Encoding(true), ct);
    }

    internal static void ShowPrintPreview(IWin32Window owner, ManagerRevenueReport report)
    {
        int dayIndex = 0;
        int movieIndex = 0;
        using var document = new PrintDocument { DocumentName = $"BaoCaoDoanhThu_{report.From:yyyyMMdd}_{report.To:yyyyMMdd}" };
        document.BeginPrint += (_, _) => { dayIndex = 0; movieIndex = 0; };
        document.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var bounds = e.MarginBounds;
            using var title = new Font("Segoe UI", 15F, FontStyle.Bold);
            using var head = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            using var body = new Font("Segoe UI", 9.5F);
            float y = bounds.Top;
            float rowHeight = body.GetHeight(g) + 6;

            if (dayIndex == 0 && movieIndex == 0)
            {
                g.DrawString("BÁO CÁO DOANH THU", title, Brushes.Black, bounds.Left, y);
                y += title.GetHeight(g) + 4;
                g.DrawString($"Từ {report.From:dd/MM/yyyy} đến {report.To:dd/MM/yyyy} · Lập lúc {report.GeneratedAt:dd/MM/yyyy HH:mm}",
                    body, Brushes.DimGray, bounds.Left, y);
                y += rowHeight;
                g.DrawString($"Tổng: {ManagerUi.Money(report.Total)} · {report.Orders} đơn · {report.Tickets} vé · " +
                             $"Vé {ManagerUi.Money(report.TicketRevenue)} · Bắp nước {ManagerUi.Money(report.ConcessionRevenue)}",
                    head, Brushes.Black, bounds.Left, y);
                y += rowHeight * 1.5f;
            }

            float[] dayColumns = { 0.16f, 0.12f, 0.12f, 0.20f, 0.20f, 0.20f };
            if (dayIndex < report.Days.Count)
            {
                y = Row(g, head, bounds, y, rowHeight, dayColumns, true,
                    "Ngày", "Số đơn", "Số vé", "Doanh thu vé", "Bắp nước", "Tổng");
                while (dayIndex < report.Days.Count && y + rowHeight <= bounds.Bottom)
                {
                    var day = report.Days[dayIndex++];
                    y = Row(g, body, bounds, y, rowHeight, dayColumns, false, day.Date.ToString("dd/MM/yyyy", Invariant),
                        day.Orders.ToString(Invariant), day.Tickets.ToString(Invariant), ManagerUi.Money(day.TicketRevenue),
                        ManagerUi.Money(day.ConcessionRevenue), ManagerUi.Money(day.Total));
                }

                if (dayIndex < report.Days.Count)
                {
                    e.HasMorePages = true;
                    return;
                }

                y += rowHeight;
            }

            float[] movieColumns = { 0.52f, 0.14f, 0.20f, 0.14f };
            if (movieIndex < report.Movies.Count && y + rowHeight * 2 <= bounds.Bottom)
            {
                y = Row(g, head, bounds, y, rowHeight, movieColumns, true, "Phim", "Số vé", "Doanh thu vé", "Tỷ trọng");
                while (movieIndex < report.Movies.Count && y + rowHeight <= bounds.Bottom)
                {
                    var movie = report.Movies[movieIndex++];
                    y = Row(g, body, bounds, y, rowHeight, movieColumns, false, movie.Title,
                        movie.Tickets.ToString(Invariant), ManagerUi.Money(movie.Revenue), ManagerUi.Percent(movie.Share));
                }
            }

            e.HasMorePages = movieIndex < report.Movies.Count;
        };

        using var preview = new PrintPreviewDialog
        {
            Document = document,
            Width = 1000,
            Height = 760,
            Text = "Xem trước báo cáo — chọn máy in \"Microsoft Print to PDF\" để lưu PDF"
        };
        preview.ShowDialog(owner);
    }

    private static float Row(Graphics g, Font font, Rectangle bounds, float y, float height, float[] widths, bool header,
        params string[] cells)
    {
        if (header)
            g.FillRectangle(Brushes.Gainsboro, bounds.Left, y, bounds.Width, height);
        float x = bounds.Left;
        using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        for (int i = 0; i < cells.Length; i++)
        {
            float width = bounds.Width * widths[i];
            g.DrawString(cells[i], font, Brushes.Black, new RectangleF(x + 4, y + 3, width - 8, height), format);
            x += width;
        }

        g.DrawLine(Pens.LightGray, bounds.Left, y + height, bounds.Right, y + height);
        return y + height;
    }

    private static string Plain(decimal value) => value.ToString("0", Invariant);

    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
