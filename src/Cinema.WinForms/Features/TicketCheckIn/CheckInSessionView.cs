using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

public partial class CheckInSessionView : UserControl
{
    private static readonly Color Blue = Color.FromArgb(37, 99, 235);
    private static readonly Color Border = Color.FromArgb(226, 232, 240);
    private readonly Font roomFont;
    private readonly Font gateFont;
    private readonly Font movieFont;
    private readonly Font countFont;
    private IReadOnlyList<PosCheckInSession> sessions = [];
    private string? loadMessage;
    private bool canRetry;
    private bool preferUpcoming;
    private DateTimeOffset nextGateChange = DateTimeOffset.MaxValue;

    public CheckInSessionView()
    {
        InitializeComponent();
        roomFont = lblRoom1.Font;
        gateFont = lblGateStatus1.Font;
        movieFont = lblMovie1.Font;
        countFont = lblTicketsChecked1.Font;
        cmbRoomFilter.SelectedIndex = 0;
        cmbRoomFilter.SelectionChangeCommitted += (_, _) => RenderSessions();
        btnOpenGates.Click += (_, _) => ChangePriority(false);
        btnUpcoming.Click += (_, _) => ChangePriority(true);
    }

    internal event Action<PosCheckInSession>? ScannerRequested;
    internal event Action<PosCheckInSession>? HistoryRequested;
    internal event EventHandler? RefreshRequested;

    internal void ShowLoadMessage(string message, bool canRetry = false)
    {
        sessions = [];
        loadMessage = message;
        this.canRetry = canRetry;
        RenderSessions();
    }

    internal void SetSessions(IReadOnlyList<PosCheckInSession> items)
    {
        if (loadMessage is null && sessions.SequenceEqual(items))
            return;
        loadMessage = null;
        canRetry = false;
        sessions = items;
        int? selectedRoom = (cmbRoomFilter.SelectedItem as RoomChoice)?.Id;
        var rooms = items.DistinctBy(item => item.AuditoriumId)
            .OrderBy(item => item.AuditoriumName)
            .Select(item => new RoomChoice(item.AuditoriumId, item.AuditoriumName)).ToArray();
        if (!cmbRoomFilter.Items.Cast<object>().Skip(1).SequenceEqual(rooms))
        {
            cmbRoomFilter.Items.Clear();
            cmbRoomFilter.Items.Add(new RoomChoice(null, "Phòng chiếu: Tất cả phòng"));
            cmbRoomFilter.Items.AddRange(rooms);
            cmbRoomFilter.SelectedIndex = Array.FindIndex(rooms, room => room.Id == selectedRoom) + 1;
        }
        RenderSessions();
    }

    internal void UpdateGateTimes()
    {
        if (DateTimeOffset.UtcNow >= nextGateChange)
            RenderSessions();
    }

    private void ChangePriority(bool upcoming)
    {
        preferUpcoming = upcoming;
        RenderSessions();
    }

    private void RenderSessions()
    {
        int? room = (cmbRoomFilter.SelectedItem as RoomChoice)?.Id;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        nextGateChange = sessions.SelectMany(item => new[]
            { item.GateOpensAt, item.GateClosesAt })
            .Where(time => time > now).DefaultIfEmpty(DateTimeOffset.MaxValue).Min();
        var cards = sessions.Where(item => item.EndsAt > now && (room is null || room == item.AuditoriumId))
            .Select(item => (Session: item, IsOpen: PosCheckInGate.IsOpen(now, item), IsClosed: now >= item.GateClosesAt))
            .OrderBy(item => item.IsClosed).ThenBy(item => item.IsOpen == preferUpcoming).ThenBy(item => item.Session.StartsAt).ToArray();
        StylePriority(btnOpenGates, !preferUpcoming);
        StylePriority(btnUpcoming, preferUpcoming);
        layoutShowtimes.SuspendLayout();
        while (layoutShowtimes.Controls.Count > 0)
            layoutShowtimes.Controls[0].Dispose();
        layoutShowtimes.RowStyles.Clear();
        layoutShowtimes.RowCount = Math.Max(1, (cards.Length + 2) / 3);
        int rowHeight = LogicalToDeviceUnits(cards.Length == 0 ? 64 : 190);
        for (int row = 0; row < layoutShowtimes.RowCount; row++)
            layoutShowtimes.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));

        if (cards.Length == 0)
        {
            string message = loadMessage ?? "Không có suất chiếu nào phù hợp.";
            Control empty = canRetry ? CreateButton(message + "  Thử lại", (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty))
                : CreateLabel(message, Font, Color.FromArgb(71, 85, 105));
            layoutShowtimes.Controls.Add(empty, 0, 0);
            layoutShowtimes.SetColumnSpan(empty, layoutShowtimes.ColumnCount);
        }

        for (int i = 0; i < cards.Length; i++)
            layoutShowtimes.Controls.Add(CreateCard(cards[i].Session, cards[i].IsOpen, cards[i].IsClosed), i % 3 * 2, i / 3);

        layoutPage.RowStyles[2].Height = rowHeight * layoutShowtimes.RowCount;
        layoutShowtimes.ResumeLayout();
        UpdateScrollSize();
    }

    private Control CreateCard(PosCheckInSession session, bool isOpen, bool isClosed)
    {
        var accent = isClosed ? Color.FromArgb(71, 85, 105) : isOpen ? Color.FromArgb(22, 101, 52) : Color.FromArgb(146, 64, 14);
        var tint = isClosed ? Border : isOpen ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 243, 199);
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Border, Padding = new Padding(1),
            Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(10)) };
        var card = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White,
            Padding = new Padding(LogicalToDeviceUnits(8)), ColumnCount = 2, RowCount = 5 };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int row = 0; row < card.RowCount; row++)
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

        var room = CreateLabel(session.AuditoriumName, roomFont, ForeColor);
        card.Controls.Add(room, 0, 0);
        var status = CreateLabel(isClosed ? "Đã đóng cổng" : isOpen ? "✓ Đang mở cổng" : "◷ Sắp mở cổng", gateFont, accent);
        status.TextAlign = ContentAlignment.MiddleCenter;
        status.BackColor = tint;
        card.Controls.Add(status, 1, 0);

        var time = CreateLabel($"◷  {session.StartsAt:HH:mm} – {session.EndsAt:HH:mm}", Font, ForeColor);
        card.Controls.Add(time, 0, 1);
        card.SetColumnSpan(time, 2);
        var film = CreateLabel($"{session.MovieTitle}   {session.AgeRating}", movieFont, ForeColor);
        film.AutoEllipsis = true;
        card.Controls.Add(film, 0, 2);
        card.SetColumnSpan(film, 2);

        var progress = new Panel { Dock = DockStyle.Fill, BackColor = Border,
            Margin = new Padding(0, LogicalToDeviceUnits(10), 0, LogicalToDeviceUnits(10)),
            AccessibleName = $"Đã vào {session.AdmittedCount} trên {session.SoldCount} vé" };
        var fill = new Panel { BackColor = Color.FromArgb(22, 163, 74), Dock = DockStyle.Left, Width = 0 };
        progress.Controls.Add(fill);
        progress.SizeChanged += (_, _) => fill.Width = session.SoldCount == 0 ? 0 :
            progress.ClientSize.Width * Math.Clamp(session.AdmittedCount, 0, session.SoldCount) / session.SoldCount;
        card.Controls.Add(progress, 0, 3);
        var count = CreateLabel($"{session.AdmittedCount}/{session.SoldCount} vé", countFont, ForeColor);
        count.TextAlign = ContentAlignment.MiddleRight;
        card.Controls.Add(count, 1, 3);

        var start = CreateButton(isClosed ? "Xem lịch sử soát vé  ›" : isOpen ? "Bắt đầu soát vé suất này  ›" :
            $"Cổng soát vé {session.GateOpensAt:HH:mm}–{session.GateClosesAt:HH:mm}", (_, _) =>
        {
            if (DateTimeOffset.UtcNow >= session.GateClosesAt)
                HistoryRequested?.Invoke(session);
            else if (PosCheckInGate.IsOpen(DateTimeOffset.UtcNow, session))
                ScannerRequested?.Invoke(session);
            else
                RefreshRequested?.Invoke(this, EventArgs.Empty);
        });
        start.AccessibleName = $"{start.Text}, {session.AuditoriumName}, {session.MovieTitle}";
        start.Enabled = isOpen || isClosed;
        if (isClosed)
        {
            start.BackColor = Color.White;
            start.ForeColor = Blue;
            start.FlatAppearance.BorderSize = 1;
            start.FlatAppearance.BorderColor = Blue;
        }
        else if (!isOpen)
        {
            start.BackColor = Border;
        }
        card.Controls.Add(start, 0, 4);
        card.SetColumnSpan(start, 2);
        panel.Controls.Add(card);
        return panel;
    }

    private static Label CreateLabel(string text, Font font, Color color) => new()
    {
        Text = text, Font = font, ForeColor = color, Dock = DockStyle.Fill, Margin = new Padding(0),
        TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true
    };

    private Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button { Text = text, Font = btnOpenGates.Font, Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat, BackColor = Blue, ForeColor = Color.White, UseMnemonic = false,
            UseVisualStyleBackColor = false, Margin = new Padding(0) };
        button.FlatAppearance.BorderSize = 0;
        button.Click += onClick;
        return button;
    }

    private static void StylePriority(Button button, bool selected)
    {
        button.BackColor = selected ? Color.FromArgb(239, 246, 255) : Color.White;
        button.ForeColor = selected ? Blue : Color.FromArgb(15, 23, 42);
        button.FlatAppearance.BorderColor = selected ? Blue : Border;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateScrollSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateScrollSize();
    }

    private void UpdateScrollSize()
    {
        Size minimumSize = LogicalToDeviceUnits(new Size(800, 496));
        int height = (int)(layoutPage.RowStyles[0].Height + layoutPage.RowStyles[1].Height + layoutPage.RowStyles[2].Height)
            + layoutPage.Padding.Vertical;
        minimumSize.Height = Math.Max(minimumSize.Height, height);
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private sealed record RoomChoice(int? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
