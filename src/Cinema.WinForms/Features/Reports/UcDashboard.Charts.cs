using System;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Reports
{
    /// <summary>Phần vẽ GDI+ của Dashboard: cột doanh thu 7 ngày, tròn theo thể loại, Top 5 phim.</summary>
    public partial class UcDashboard
    {
        private const int MaxGenreSlices = 6;
        private const decimal ChartHeadroom = 1.2m;

        private static readonly Color[] SliceColors =
        {
            ColorTranslator.FromHtml("#2563EB"), ColorTranslator.FromHtml("#D97706"), ColorTranslator.FromHtml("#16A34A"),
            ColorTranslator.FromHtml("#DB2777"), ColorTranslator.FromHtml("#7C3AED"), ColorTranslator.FromHtml("#0891B2"),
            ColorTranslator.FromHtml("#94A3B8")
        };

        /// <summary>Bố trí lại hàng dưới thành 3 thẻ: biểu đồ cột | biểu đồ tròn thể loại | Top 5 phim.</summary>
        private void SetupCharts()
        {
            foreach (Control control in chartArea.Controls)
                control.Visible = false;
            foreach (Control control in topCard.Controls)
                control.Visible = control == lblTopTitle;

            // Đặt tiêu đề cố định trên cùng, vùng vẽ biểu đồ lấp đầy phần bên dưới để không bao giờ bị đè chữ.
            chartCard.Padding = new Padding(14, 10, 14, 12);
            lblChartTitle.Dock = DockStyle.Top;
            lblChartTitle.AutoSize = false;
            lblChartTitle.Height = 32;
            lblChartTitle.TextAlign = ContentAlignment.MiddleLeft;
            chartArea.Dock = DockStyle.Fill;
            chartCard.Controls.SetChildIndex(lblChartTitle, 1);
            chartCard.Controls.SetChildIndex(chartArea, 0);

            lblGenreTitle.Font = lblTopTitle.Font;
            lblGenreTitle.ForeColor = lblTopTitle.ForeColor;
            genreCard.Controls.Add(lblGenreTitle);
            genreCard.Paint += UiTheme.DrawCardBorder;
            lblTopTitle.Text = "Top 5 phim doanh thu";

            tlpBottom.SuspendLayout();
            tlpBottom.ColumnCount = 3;
            tlpBottom.ColumnStyles.Clear();
            tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F));
            tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F));
            tlpBottom.SetColumn(topCard, 2);
            tlpBottom.Controls.Add(genreCard, 1, 0);
            tlpBottom.ResumeLayout();

            foreach (var panel in new[] { chartArea, genreCard, topCard })
            {
                ManagerUi.EnableDoubleBuffer(panel);
                panel.Resize += (_, _) => panel.Invalidate();
            }
            chartArea.Paint += PaintRevenueChart;
            genreCard.Paint += PaintGenreShares;
            topCard.Paint += PaintTopMovies;
        }

        /// <summary>
        /// Biểu đồ cột chồng doanh thu 7 ngày gần nhất (vé + bắp nước): trục Y có mốc tiền, lưới ngang,
        /// đỉnh trục cao hơn cột lớn nhất ~20% để nhãn tổng không chạm khung.
        /// </summary>
        private void PaintRevenueChart(object? sender, PaintEventArgs e)
        {
            var g = Prepare(e);
            var area = chartArea.ClientRectangle;
            using var muted = new SolidBrush(UiTheme.TextMuted);
            using var text = new SolidBrush(UiTheme.TextMain);
            using var font = new Font("Segoe UI", 8.5F);
            using var bold = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            using var ticketBrush = new SolidBrush(UiTheme.Primary);
            using var concessionBrush = new SolidBrush(UiTheme.Amber);

            g.FillRectangle(ticketBrush, 4, 6, 10, 10);
            g.DrawString("Vé", font, muted, 18, 3);
            g.FillRectangle(concessionBrush, 52, 6, 10, 10);
            g.DrawString("Bắp nước", font, muted, 66, 3);
            g.DrawString("7 ngày gần nhất", font, muted, 140, 3);

            if (trend is null)
            {
                g.DrawString(api is null ? "Chưa kết nối máy chủ." : "Đang tải dữ liệu…", font, muted, 4, 32);
                return;
            }

            const int axisWidth = 70, rightPad = 12, topPad = 34, bottomPad = 40;
            var plot = new Rectangle(axisWidth, topPad, area.Width - axisWidth - rightPad, area.Height - topPad - bottomPad);
            if (plot.Width < 120 || plot.Height < 60)
                return;

            var days = trend.Last7Days;
            decimal max = days.Count == 0 ? 0 : days.Max(day => Math.Max(0, day.TicketRevenue) + Math.Max(0, day.ConcessionRevenue));
            decimal min = days.Count == 0 ? 0 : days.Min(day => Math.Min(0, day.TicketRevenue) + Math.Min(0, day.ConcessionRevenue));
            decimal step = NiceStep((max - min) * ChartHeadroom / 4);
            int upperTicks = (int)Math.Ceiling(max * ChartHeadroom / step);
            int lowerTicks = (int)Math.Ceiling(-min * ChartHeadroom / step);
            if (upperTicks + lowerTicks == 0)
                upperTicks = 4;
            float scale = plot.Height / (float)(step * (upperTicks + lowerTicks));
            float baseline = plot.Bottom - (float)(lowerTicks * step) * scale;

            using var gridPen = new Pen(UiTheme.Border) { DashStyle = DashStyle.Dash };
            using var axisPen = new Pen(UiTheme.TextMuted);
            using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            using var center = new StringFormat { Alignment = StringAlignment.Center };

            for (int i = -lowerTicks; i <= upperTicks; i++)
            {
                float y = baseline - (float)(step * i) * scale;
                if (i != 0)
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                g.DrawString(i == 0 ? "0" : Short(step * i), font, muted, new RectangleF(0, y - 9, axisWidth - 8, 18), right);
            }
            g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
            g.DrawLine(axisPen, plot.Left, baseline, plot.Right, baseline);

            float slot = (float)plot.Width / Math.Max(1, days.Count);
            float barWidth = Math.Min(48, slot * 0.55f);
            var today = DateOnly.FromDateTime(trend.GeneratedAt.DateTime);
            for (int i = 0; i < days.Count; i++)
            {
                var day = days[i];
                float x = plot.Left + slot * i + (slot - barWidth) / 2;
                float ticketHeight = (float)day.TicketRevenue * scale;
                float concessionHeight = (float)day.ConcessionRevenue * scale;
                if (ticketHeight != 0)
                    g.FillRectangle(ticketBrush, x, Math.Min(baseline, baseline - ticketHeight), barWidth, Math.Abs(ticketHeight));
                float concessionStart = baseline - (concessionHeight > 0 ? Math.Max(0, ticketHeight) : Math.Min(0, ticketHeight));
                if (concessionHeight != 0)
                    g.FillRectangle(concessionBrush, x, Math.Min(concessionStart, concessionStart - concessionHeight),
                        barWidth, Math.Abs(concessionHeight));
                if (day.Total != 0)
                    g.DrawString(Short(day.Total), bold, text,
                        new RectangleF(x - 24, baseline - Math.Max(0, ticketHeight) - Math.Max(0, concessionHeight) - 18,
                            barWidth + 48, 16), center);

                bool isToday = day.Date == today;
                g.DrawString(day.Date.ToString("dd/MM"), isToday ? bold : font, isToday ? text : muted,
                    new RectangleF(x - 24, plot.Bottom + 6, barWidth + 48, 16), center);
                g.DrawString(WeekDay(day.Date), font, muted, new RectangleF(x - 24, plot.Bottom + 21, barWidth + 48, 16), center);
            }

            if (max == 0 && min == 0)
                DrawCentered(g, "Chưa ghi nhận doanh thu trong 7 ngày gần nhất.",
                    font, muted, plot);
        }

        /// <summary>Biểu đồ tròn tỷ trọng vé bán theo thể loại trong kỳ; quá 6 thể loại thì gộp phần còn lại vào "Khác".</summary>
        private void PaintGenreShares(object? sender, PaintEventArgs e)
        {
            var g = Prepare(e);
            using var font = new Font("Segoe UI", 8.5F);
            using var bold = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            using var text = new SolidBrush(UiTheme.TextMain);
            using var muted = new SolidBrush(UiTheme.TextMuted);
            var content = Rectangle.FromLTRB(14, lblGenreTitle.Bottom + 10, genreCard.ClientSize.Width - 14,
                genreCard.ClientSize.Height - 12);
            if (summary is null || content.Width < 60 || content.Height < 60)
                return;

            var slices = GenreSlices(summary.Genres);
            if (slices.Count == 0)
            {
                DrawCentered(g, $"Chưa có vé bán trong kỳ\n{RangeText}.", font, muted, content);
                return;
            }

            const int legendRowHeight = 22;
            int legendHeight = slices.Count * legendRowHeight;
            int diameter = Math.Max(40, Math.Min(content.Width - 20, content.Height - legendHeight - 16));
            var pie = new Rectangle(content.Left + (content.Width - diameter) / 2, content.Top, diameter, diameter);

            float start = -90;
            using var separator = new Pen(UiTheme.CardBg, 2);
            for (int i = 0; i < slices.Count; i++)
            {
                float sweep = (float)(slices[i].Share * 360);
                using var brush = new SolidBrush(SliceColors[i % SliceColors.Length]);
                g.FillPie(brush, pie, start, sweep);
                if (slices.Count > 1)
                    g.DrawPie(separator, pie, start, sweep);
                start += sweep;
            }

            using var ellipsis = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            using var right = new StringFormat { Alignment = StringAlignment.Far };
            float y = pie.Bottom + 14;
            for (int i = 0; i < slices.Count && y + legendRowHeight <= content.Bottom + 4; i++)
            {
                var slice = slices[i];
                using var brush = new SolidBrush(SliceColors[i % SliceColors.Length]);
                g.FillRectangle(brush, content.Left, y + 3, 10, 10);
                g.DrawString(slice.Genre, font, text, new RectangleF(content.Left + 16, y, content.Width - 120, 18), ellipsis);
                g.DrawString($"{ManagerUi.Percent(slice.Share)} · {slice.Tickets} vé", bold, text,
                    new RectangleF(content.Right - 110, y, 110, 18), right);
                y += legendRowHeight;
            }
        }

        private static List<ManagerGenreShare> GenreSlices(IReadOnlyList<ManagerGenreShare> genres)
        {
            var slices = genres.Where(genre => genre.Tickets > 0).ToList();
            if (slices.Count <= MaxGenreSlices)
                return slices;

            var rest = slices.Skip(MaxGenreSlices - 1).ToList();
            return slices.Take(MaxGenreSlices - 1)
                .Append(new ManagerGenreShare("Khác", rest.Sum(genre => genre.Tickets), rest.Sum(genre => genre.Revenue),
                    rest.Sum(genre => genre.Share)))
                .ToList();
        }

        /// <summary>Top 5 phim doanh thu cao nhất trong kỳ báo cáo.</summary>
        private void PaintTopMovies(object? sender, PaintEventArgs e)
        {
            if (summary is null)
                return;
            var g = Prepare(e);
            int left = 14, right = topCard.ClientSize.Width - 14;
            float y = lblTopTitle.Bottom + 14;
            using var nameFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            using var smallFont = new Font("Segoe UI", 8.5F);
            using var text = new SolidBrush(UiTheme.TextMain);
            using var muted = new SolidBrush(UiTheme.TextMuted);
            using var track = new SolidBrush(UiTheme.Border);
            using var fill = new SolidBrush(UiTheme.Primary);
            using var ellipsis = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            var movies = summary.TopMovies;
            if (movies.Count == 0)
            {
                g.DrawString($"Chưa có vé bán trong kỳ {RangeText}.", smallFont, muted, left, y);
                return;
            }

            double best = Math.Max(0.0001, movies.Max(movie => movie.Share));
            for (int i = 0; i < movies.Count; i++)
            {
                var movie = movies[i];
                g.DrawString($"{i + 1}. {movie.Title}", nameFont, text, new RectangleF(left, y, right - left - 60, 20), ellipsis);
                g.DrawString(ManagerUi.Percent(movie.Share), nameFont, text, right - 52, y);
                y += 22;
                g.FillRectangle(track, left, y, right - left, 8);
                g.FillRectangle(fill, left, y, (float)((right - left) * movie.Share / best), 8);
                y += 12;
                g.DrawString($"{ManagerUi.Money(movie.Revenue)} · {movie.Tickets} vé", smallFont, muted, left, y);
                y += 26;
            }
        }

        private static Graphics Prepare(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            return e.Graphics;
        }

        private static void DrawCentered(Graphics g, string message, Font font, Brush brush, Rectangle bounds)
        {
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(message, font, brush, bounds, center);
        }

        /// <summary>Bước chia trục đẹp: 1, 2, 5 × 10^n (tối thiểu 100.000 đ).</summary>
        private static decimal NiceStep(decimal raw)
        {
            if (raw <= 100_000)
                return 100_000;
            double exponent = Math.Floor(Math.Log10((double)raw));
            decimal magnitude = (decimal)Math.Pow(10, exponent);
            decimal fraction = raw / magnitude;
            decimal nice = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10;
            return nice * magnitude;
        }

        private static string WeekDay(DateOnly date) => date.DayOfWeek switch
        {
            DayOfWeek.Monday => "T2",
            DayOfWeek.Tuesday => "T3",
            DayOfWeek.Wednesday => "T4",
            DayOfWeek.Thursday => "T5",
            DayOfWeek.Friday => "T6",
            DayOfWeek.Saturday => "T7",
            _ => "CN"
        };

        private static string Short(decimal value) => value switch
        {
            >= 1_000_000_000 => (value / 1_000_000_000).ToString("0.#") + " tỷ",
            >= 1_000_000 => (value / 1_000_000).ToString("0.#") + " tr",
            >= 1_000 => (value / 1_000).ToString("0") + "k",
            _ => value.ToString("0")
        };
    }
}
