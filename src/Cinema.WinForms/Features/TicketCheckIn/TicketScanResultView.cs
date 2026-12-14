using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

public partial class TicketScanResultView : UserControl
{
    private readonly Label lblResultDetail;
    private bool canConfirm;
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
        checkInHeader.ChangeSessionRequested += (_, _) => ChangeSessionRequested?.Invoke(this, EventArgs.Empty);
        checkInHeader.HistoryRequested += (_, _) => HistoryRequested?.Invoke(this, EventArgs.Empty);
        btnConfirm.Enabled = false;
    }

    internal event EventHandler? ChangeSessionRequested;
    internal event EventHandler? BackRequested;
    internal event EventHandler? ConfirmRequested;
    internal event EventHandler? HistoryRequested;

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
        }
        groupSeats.Visible = accepted && result.SeatCode?.Contains(',') == true;
        groupSeats.Text = result.SeatCode;
        if (groupSeats.Visible)
            lblSeatCode.Text = string.Empty;
        lblResultSession.Text = $"{result.Session.AuditoriumName}  ·  Suất {result.Session.StartsAt:HH:mm}";
        lblResultDetail.Text = result.Detail;
        SetBusy(false);
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    internal void SetBusy(bool busy)
    {
        btnConfirm.Enabled = canConfirm && !busy;
        btnConfirm.BackColor = btnConfirm.Enabled ? Color.FromArgb(37, 99, 235) : Color.FromArgb(226, 232, 240);
        btnConfirm.Text = busy ? "Đang xác nhận…" : "Xác nhận qua cổng (Space)";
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
