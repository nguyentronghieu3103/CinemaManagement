using System.Drawing.Drawing2D;
using System.Globalization;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Controls;

public partial class SeatMapControl : UserControl
{
    private static readonly Color StandardColor = Color.FromArgb(226, 232, 240);
    private static readonly Color VipColor = Color.FromArgb(237, 233, 254);
    private static readonly Color CoupleColor = Color.FromArgb(252, 231, 243);
    private static readonly Color SelectedColor = Color.FromArgb(37, 99, 235);
    private static readonly Color SoldColor = Color.FromArgb(148, 163, 184);
    private static readonly Color BlockedColor = Color.FromArgb(203, 213, 225);
    private static readonly Color HeldColor = Color.FromArgb(254, 243, 199);
    private static readonly Color HeldTextColor = Color.FromArgb(146, 64, 14);

    private readonly Dictionary<string, Button> seatButtons = [];

    public SeatMapControl()
    {
        InitializeComponent();
        flowLegend.Controls.Add(new Label
        {
            Text = "–  Đã khóa", BackColor = BlockedColor, TextAlign = ContentAlignment.MiddleCenter,
            Size = lblSelected.Size, Margin = lblSelected.Margin
        });
    }

    internal event Action<AuditoriumSeat>? SeatClicked;

    internal void SetSeats(IReadOnlyList<AuditoriumSeat> seats, int rowCount, int columnCount)
    {
        seatGrid.SuspendLayout();
        try
        {
            while (seatGrid.Controls.Count > 0)
            {
                seatGrid.Controls[0].Dispose();
            }

            seatButtons.Clear();
            foreach (var seat in seats)
            {
                rowCount = Math.Max(rowCount, seat.Row);
                columnCount = Math.Max(columnCount, seat.Column + seat.Places - 1);
            }

            SetGridSize(rowCount, columnCount);
            var columns = seats.SelectMany(seat => Enumerable.Range(seat.Column, seat.Places)).Distinct().Order();
            foreach (int column in columns)
            {
                seatGrid.Controls.Add(CreateCaption(column.ToString(CultureInfo.InvariantCulture)), column, 0);
            }

            foreach (int row in seats.Select(seat => seat.Row).Distinct().Order())
            {
                string rowName = RowCaption(row);
                seatGrid.Controls.Add(CreateCaption(rowName), 0, row);
                seatGrid.Controls.Add(CreateCaption(rowName), seatGrid.ColumnCount - 1, row);
            }

            foreach (AuditoriumSeat seat in seats)
            {
                AddSeat(seat);
            }
        }
        finally
        {
            seatGrid.ResumeLayout(true);
        }

        pnlViewport.AutoScrollPosition = Point.Empty;
        CenterMap();
    }

    internal void SetSelected(AuditoriumSeat seat, bool selected)
    {
        Button button = seatButtons[seat.Code];

        (Color background, Color foreground, string mark) = (selected, seat.Availability, seat.Type) switch
        {
            (true, _, _) => (SelectedColor, Color.White, "✓"),
            (_, PosSeatAvailability.Sold, _) => (SoldColor, ForeColor, "×"),
            (_, PosSeatAvailability.Held, _) => (HeldColor, HeldTextColor, "◷"),
            (_, PosSeatAvailability.Blocked, _) => (BlockedColor, ForeColor, "–"),
            (_, _, SeatType.Vip) => (VipColor, Color.FromArgb(91, 33, 182), "V"),
            (_, _, SeatType.Couple) => (CoupleColor, Color.FromArgb(157, 23, 77), "2"),
            _ => (StandardColor, ForeColor, string.Empty)
        };

        button.BackColor = background;
        button.ForeColor = foreground;
        button.FlatAppearance.BorderColor = selected ? Color.FromArgb(29, 78, 216) : SoldColor;
        button.FlatAppearance.MouseOverBackColor = button.TabStop ? ControlPaint.Light(background, 0.1f) : background;
        button.FlatAppearance.MouseDownBackColor = background;
        button.Text = mark;
        button.AccessibleDescription = selected ? "Đang chọn" : AvailabilityCaption(seat.Availability);
    }

    private void AddSeat(AuditoriumSeat seat)
    {
        bool selectable = seat.CanSelect;
        string description = $"{seat.Code} · {seat.TypeName}";
        description += seat.HasPrice ? $" · {AuditoriumSeat.FormatPrice(seat.Price)}" : " · Chưa có giá vé";

        int horizontalMargin = LogicalToDeviceUnits(3);
        int verticalMargin = LogicalToDeviceUnits(1);
        var button = new Button
        {
            Name = $"seat{seat.Code}",
            AccessibleName = description,
            AutoSize = false,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(horizontalMargin, verticalMargin, horizontalMargin, verticalMargin),
            TabIndex = seatButtons.Count,
            TabStop = selectable,
            Cursor = selectable ? Cursors.Hand : Cursors.Default,
            UseVisualStyleBackColor = false
        };

        if (selectable)
        {
            button.Click += (_, _) => SeatClicked?.Invoke(seat);
        }
        seatToolTip.SetToolTip(button, $"{description} · {AvailabilityCaption(seat.Availability)}");
        seatButtons.Add(seat.Code, button);
        SetSelected(seat, false);
        seatGrid.Controls.Add(button, seat.Column, seat.Row);
        seatGrid.SetColumnSpan(button, seat.Places);
    }

    private void SetGridSize(int rows, int columns)
    {
        seatGrid.ColumnStyles.Clear();
        seatGrid.RowStyles.Clear();
        seatGrid.ColumnCount = columns + 2;
        seatGrid.RowCount = rows + 1;
        seatGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(34)));
        for (int column = 0; column < columns; column++)
            seatGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
        seatGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(36)));
        for (int row = 0; row <= rows; row++)
            seatGrid.RowStyles.Add(new RowStyle(SizeType.Absolute));
    }

    private static string AvailabilityCaption(PosSeatAvailability availability) => availability switch
    {
        PosSeatAvailability.Sold => "Đã bán",
        PosSeatAvailability.Held => "Đang giữ",
        PosSeatAvailability.Blocked => "Đã khóa",
        _ => "Trống"
    };

    private static string RowCaption(int row)
    {
        string label = string.Empty;
        while (row > 0)
        {
            row--;
            label = (char)('A' + row % 26) + label;
            row /= 26;
        }

        return label;
    }

    private static Label CreateCaption(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty,
        TextAlign = ContentAlignment.MiddleCenter
    };

    private void PnlViewport_Resize(object? sender, EventArgs e) => CenterMap();

    private void CenterMap()
    {
        bool compact = pnlViewport.Height < LogicalToDeviceUnits(472);
        int screenHeight = LogicalToDeviceUnits(compact ? 40 : 57);
        int columnsHeight = LogicalToDeviceUnits(compact ? 20 : 24);
        int seatHeight = LogicalToDeviceUnits(compact ? 23 : 30);
        int gridHeight = columnsHeight + (seatGrid.RowCount - 1) * seatHeight;
        int scrollbarWidth = SystemInformation.VerticalScrollBarWidth;
        int seatsWidth = LogicalToDeviceUnits(70 + 34 * (seatGrid.ColumnCount - 2));
        int legendWidth = flowLegend.Padding.Horizontal + flowLegend.Controls.Cast<Control>()
            .Sum(label => label.Width + label.Margin.Horizontal);
        int mapWidth = Math.Max(seatsWidth,
            Math.Min(pnlViewport.ClientSize.Width - scrollbarWidth, Math.Max(legendWidth, LogicalToDeviceUnits(620))));
        int legendHeight = Math.Max(LogicalToDeviceUnits(compact ? 36 : 51),
            flowLegend.GetPreferredSize(new Size(mapWidth, 0)).Height + flowLegend.Margin.Vertical);
        int mapHeight = screenHeight + gridHeight + legendHeight;

        pnlViewport.SuspendLayout();
        layoutMap.SuspendLayout();
        seatGrid.SuspendLayout();
        try
        {
            seatGrid.RowStyles[0].Height = columnsHeight;
            for (int row = 1; row < seatGrid.RowCount; row++)
            {
                seatGrid.RowStyles[row].Height = seatHeight;
            }

            layoutMap.RowStyles[0].Height = screenHeight;
            layoutMap.RowStyles[1].Height = gridHeight;
            layoutMap.RowStyles[2].Height = legendHeight;
            layoutMap.Size = new Size(mapWidth, mapHeight);
            pnlViewport.AutoScrollMinSize = layoutMap.Size;
            Point offset = pnlViewport.AutoScrollPosition;
            int x = Math.Max(0, (pnlViewport.ClientSize.Width - mapWidth) / 2);
            layoutMap.Location = new Point(x + offset.X, offset.Y);
        }
        finally
        {
            seatGrid.ResumeLayout(true);
            layoutMap.ResumeLayout(true);
            pnlViewport.ResumeLayout(true);
        }
    }

    private void PnlScreen_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float inset = pnlScreen.Width * 0.10f;
        float right = pnlScreen.Width - inset;
        float bottom = pnlScreen.Height - LogicalToDeviceUnits(5);
        float rise = LogicalToDeviceUnits(9);
        using var border = new Pen(SoldColor, LogicalToDeviceUnits(3));
        e.Graphics.DrawBezier(border, inset, bottom, inset * 2, bottom - rise, right - inset, bottom - rise, right, bottom);
    }
}

internal enum SeatType
{
    Standard,
    Vip,
    Couple
}

internal sealed record AuditoriumSeat(int Id, int Row, int Column, string Code, SeatType Type, decimal Price,
    PosSeatAvailability Availability, bool HasPrice)
{
    internal static readonly CultureInfo MoneyCulture = CultureInfo.GetCultureInfo("vi-VN");

    public string TypeName => Type switch
    {
        SeatType.Vip => "VIP",
        SeatType.Couple => "Đôi",
        _ => "Thường"
    };

    internal int Places => Type == SeatType.Couple ? 2 : 1;

    internal bool CanSelect => HasPrice && Availability == PosSeatAvailability.Available;

    internal static string FormatPrice(decimal price) => $"{price.ToString("N0", MoneyCulture)} đ";
}
