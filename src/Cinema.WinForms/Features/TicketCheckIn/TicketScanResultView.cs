using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

public partial class TicketScanResultView : UserControl
{
    private readonly Label lblResultDetail;
    private readonly System.Windows.Forms.Timer nextTicketTimer = new() { Interval = 2000 };
    private bool canConfirm;
    private readonly FlowLayoutPanel seatChoices = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, Visible = false, AccessibleName = "Chọn ghế vào cổng"
    };
    private readonly Button btnUndo = new()
    {
        Text = "Hoàn tác", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = Color.White,
        ForeColor = Color.FromArgb(153, 27, 27), Margin = new Padding(0), UseMnemonic = false, Visible = false
    };
    private readonly TextBox groupSeats = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
        TextAlign = HorizontalAlignment.Center, BorderStyle = BorderStyle.None, Visible = false
    };

    public TicketScanResultView()
    {
        InitializeComponent();
        lblResultDetail = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true, UseMnemonic = false, ForeColor = lblResultSession.ForeColor };
        layoutResult.Controls.Add(lblResultDetail, 0, 4);
        btnUndo.Font = btnBack.Font;
        btnUndo.FlatAppearance.BorderColor = btnUndo.ForeColor;
        btnUndo.Click += (_, _) =>
        {
            nextTicketTimer.Stop();
            UndoRequested?.Invoke(AdmittedScanIds, groupSeats.Text);
        };
        nextTicketTimer.Tick += (_, _) =>
        {
            nextTicketTimer.Stop();
            NextTicketDue?.Invoke(groupSeats.Text);
        };
        Disposed += (_, _) => nextTicketTimer.Dispose();
        layoutFooter.ColumnCount = 3;
        layoutFooter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 0));
        layoutFooter.Controls.Add(btnUndo, 2, 0);
        checkInHeader.ChangeSessionRequested += (_, _) => ChangeSessionRequested?.Invoke(this, EventArgs.Empty);
        checkInHeader.HistoryRequested += (_, _) => HistoryRequested?.Invoke(this, EventArgs.Empty);
        btnConfirm.Enabled = false;
    }

    internal event EventHandler? ChangeSessionRequested;
    internal event EventHandler? BackRequested;
    internal event EventHandler? ConfirmRequested;
    internal event EventHandler? HistoryRequested;
    internal event Action<IReadOnlyList<long>, string>? UndoRequested;

    /// <summary>Đã hiện kết quả đủ lâu, chuyển sang vé tiếp theo. Tham số là các ghế vừa vào.</summary>
    internal event Action<string>? NextTicketDue;

    /// <summary>Các vé nhân viên đang chọn cho vào; null nếu lượt quét chỉ có một vé.</summary>
    internal IReadOnlyList<int>? SelectedTicketIds => seatChoices.Controls.Count == 0 ? null :
        seatChoices.Controls.OfType<CheckBox>().Where(box => box.Checked).Select(box => (int)box.Tag!).ToArray();

    private IReadOnlyList<long> AdmittedScanIds { get; set; } = [];

    internal bool HandleHistoryShortcut(Keys keyData) => checkInHeader.HandleHistoryShortcut(keyData);

    internal void ShowResult(PosTicketScanResult result)
    {
        checkInHeader.SetSession(result.Session);
        canConfirm = result.Status == PosTicketScanStatus.Valid && result.VerificationId is not null;
        bool accepted = canConfirm || result.Status == PosTicketScanStatus.Admitted;
        lblResultStatus.Text = (accepted ? "✓  " : "✕  ") + TicketScanStatusText.Get(result.Status);
        lblResultStatus.BackColor = accepted ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
        lblResultStatus.ForeColor = accepted ? Color.FromArgb(22, 101, 52) : Color.FromArgb(153, 27, 27);
        lblSeatCode.Text = accepted ? result.SeatCode ?? "—" : "—";
        if (groupSeats.Parent is null)
        {
            groupSeats.Font = lblResultSession.Font;
            lblSeatCode.Controls.Add(groupSeats);
            seatChoices.Font = lblResultStatus.Font;
            lblSeatCode.Controls.Add(seatChoices);
        }
        ShowSeatChoices(canConfirm ? result.GroupSeats ?? [] : []);
        bool choosing = seatChoices.Controls.Count > 0;
        bool severalSeats = accepted && !choosing && result.SeatCode?.Contains(',') == true;
        groupSeats.Visible = severalSeats;
        groupSeats.Text = result.SeatCode;
        if (severalSeats || choosing)
            lblSeatCode.Text = string.Empty;
        lblSeatCaption.Text = choosing ? "Chọn ghế vào bây giờ" : "Ghế";
        AdmittedScanIds = result.AdmittedScanIds ?? [];
        ShowFooter(result.Status == PosTicketScanStatus.Admitted);
        lblResultSession.Text = $"{result.Session.AuditoriumName}  ·  Suất {result.Session.StartsAt:HH:mm}";
        lblResultDetail.Text = result.Detail;
        SetBusy(false);
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    private void ShowSeatChoices(IReadOnlyList<PosGroupSeat> seats)
    {
        seatChoices.SuspendLayout();
        while (seatChoices.Controls.Count > 0)
            seatChoices.Controls[0].Dispose();
        foreach (var seat in seats)
        {
            var box = new CheckBox { Text = seat.SeatCode, Tag = seat.TicketId, Checked = true, AutoSize = true,
                UseMnemonic = false, Margin = new Padding(LogicalToDeviceUnits(12), LogicalToDeviceUnits(4), LogicalToDeviceUnits(12), 0) };
            box.CheckedChanged += (_, _) => SetBusy(false);
            // Trả con trỏ về nút xác nhận để phím Space không bỏ chọn nhầm ghế vừa bấm.
            box.MouseUp += (_, _) => FocusAction();
            seatChoices.Controls.Add(box);
        }
        seatChoices.ResumeLayout();
        seatChoices.Visible = seats.Count > 0;
    }

    private void ShowFooter(bool admitted)
    {
        bool canUndo = admitted && AdmittedScanIds.Count > 0;
        btnUndo.Visible = canUndo;
        btnConfirm.Visible = !admitted;
        btnBack.Text = admitted ? "Quét vé tiếp theo" : "Quay lại quét";
        layoutFooter.ColumnStyles[0].Width = canUndo ? 65 : admitted ? 100 : 40;
        layoutFooter.ColumnStyles[1].Width = admitted ? 0 : 60;
        layoutFooter.ColumnStyles[2].Width = canUndo ? 35 : 0;
    }

    /// <summary>Quét bằng camera thì tự sang vé tiếp theo, sau khi nhân viên đã kịp thấy kết quả.</summary>
    internal void ContinueAutomatically() => nextTicketTimer.Start();

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
            nextTicketTimer.Stop();
    }

    internal void SetBusy(bool busy)
    {
        int? chosen = SelectedTicketIds?.Count;
        seatChoices.Enabled = !busy;
        btnUndo.Enabled = !busy;
        btnConfirm.Enabled = canConfirm && !busy && chosen != 0;
        btnConfirm.BackColor = btnConfirm.Enabled ? Color.FromArgb(37, 99, 235) : Color.FromArgb(226, 232, 240);
        btnConfirm.Text = busy ? "Đang xác nhận…" : chosen == 0 ? "Chọn ghế vào cổng" :
            chosen is null ? "Xác nhận qua cổng (Space)" : $"Xác nhận {chosen} vé qua cổng (Space)";
    }

    internal void ShowError(string message) => lblResultDetail.Text = message;

    internal void FocusAction()
    {
        if (btnConfirm.Enabled)
            btnConfirm.Select();
        else
            btnBack.Select();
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
        Size minimumSize = LogicalToDeviceUnits(new Size(688, 512));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void BtnBack_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);

    private void btnConfirm_Click(object sender, EventArgs e) => ConfirmRequested?.Invoke(this, EventArgs.Empty);
}
