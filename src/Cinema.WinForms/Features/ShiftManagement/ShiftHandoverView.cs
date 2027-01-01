using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShiftManagement;

public partial class ShiftHandoverView : UserControl
{
    private readonly (int Value, TextBox Input, Label Amount)[] denominations;
    private readonly Button btnAiVariance;
    private PosShiftDetail? detail;
    private bool busy;
    private bool binding;

    public ShiftHandoverView()
    {
        InitializeComponent();
        btnAiVariance = UiTheme.SecondaryButton("✨ AI Kiểm tra lệch ca");
        btnAiVariance.ForeColor = UiTheme.Primary;
        btnAiVariance.FlatAppearance.BorderColor = UiTheme.Primary;
        btnAiVariance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        btnAiVariance.Height = 28;
        btnAiVariance.AutoSize = true;
        btnAiVariance.Padding = new Padding(8, 0, 8, 0);
        btnAiVariance.Margin = new Padding(8, 0, 0, 4);
        btnAiVariance.Click += (_, _) =>
        {
            if (detail is { } selected && !busy && ReadCounts() is { } counts)
            {
                decimal counted = counts.Sum(c => (decimal)c.Quantity * c.Denomination);
                AiVarianceRequested?.Invoke(selected.Shift.Id, counted);
            }
        };

        var noteHeader = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        noteHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        noteHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        noteHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutHandoverNote.Controls.Remove(lblHandoverNote);
        lblHandoverNote.Dock = DockStyle.Fill;
        noteHeader.Controls.Add(lblHandoverNote, 0, 0);
        noteHeader.Controls.Add(btnAiVariance, 1, 0);
        if (layoutHandoverNote.RowStyles.Count > 0)
            layoutHandoverNote.RowStyles[0] = new RowStyle(SizeType.Absolute, Math.Max(layoutHandoverNote.RowStyles[0].Height, LogicalToDeviceUnits(34)));
        layoutHandoverNote.Controls.Add(noteHeader, 0, 0);

        denominations =
        [
            (500000, txtBills500000, lblAmount500000), (200000, txtBills200000, lblAmount200000),
            (100000, txtBills100000, lblAmount100000), (50000, txtBills50000, lblAmount50000),
            (20000, txtBills20000, lblAmount20000), (10000, txtBills10000, lblAmount10000),
            (5000, txtBills5000, lblAmount5000), (2000, txtBills2000, lblAmount2000),
            (1000, txtBills1000, lblAmount1000)
        ];
        foreach (var (_, input, _) in denominations)
        {
            input.MaxLength = 10;
            input.TextChanged += (_, _) => RefreshCounts();
        }
        txtHandoverNote.MaxLength = 500;
        txtHandoverNote.TextChanged += (_, _) => RefreshCounts();
        btnSubmitHandover.Click += (_, _) =>
        {
            if (detail is { } selected && btnSubmitHandover.Enabled && ReadCounts() is { } counts)
                HandoverSubmitted?.Invoke(selected.Shift.Id, new(counts, txtHandoverNote.Text));
        };
    }

    internal event EventHandler? BackRequested;
    internal event Action<int, PosShiftHandover>? HandoverSubmitted;
    internal event Action<int, decimal>? AiVarianceRequested;

    internal void SetAiVarianceBusy(bool isBusy)
    {
        btnAiVariance.Enabled = !isBusy && !busy;
        btnAiVariance.Text = isBusy ? "✨ AI đang soi…" : "✨ AI Kiểm tra lệch ca";
    }

    internal void ApplyAiVarianceNote(string suggestedNote)
    {
        if (!string.IsNullOrWhiteSpace(suggestedNote))
        {
            txtHandoverNote.Text = suggestedNote.Length > txtHandoverNote.MaxLength
                ? suggestedNote[..txtHandoverNote.MaxLength]
                : suggestedNote;
            RefreshCounts();
        }
    }

    internal void ShowFor(PosShiftDetail selected)
    {
        detail = selected;
        lblShiftDetails.Text = $"{selected.Shift.Label} · {selected.Shift.Terminal} · {selected.Shift.OpenedAt.ToOffset(CinemaLocalTime.Offset):dd/MM/yyyy HH:mm}";
        lblOpeningCashValue.Text = AuditoriumSeat.FormatPrice(selected.OpeningCash);
        lblCashReceivedValue.Text = AuditoriumSeat.FormatPrice(selected.CashSales);
        lblCashRefundValue.Text = AuditoriumSeat.FormatPrice(selected.CashRefunds);
        lblExpectedCashValue.Text = AuditoriumSeat.FormatPrice(selected.ExpectedCash);
        lblHandoverNote.Text = selected.Shift.NeedsRecount ? $"Yêu cầu kiểm lại: {selected.Shift.ReviewNote}" : "Ghi chú bàn giao";
        binding = true;
        var counts = selected.Counts.ToDictionary(count => count.Denomination, count => count.Quantity);
        foreach (var (value, input, _) in denominations)
            input.Text = counts.GetValueOrDefault(value).ToString();
        txtHandoverNote.Text = selected.ClosingNote ?? "";
        binding = false;
        SetBusy(false);
    }

    internal void SetBusy(bool value)
    {
        busy = value;
        btnBackToOverview.Enabled = !value;
        foreach (var (_, input, _) in denominations)
            input.ReadOnly = value;
        txtHandoverNote.ReadOnly = value;
        RefreshCounts();
    }

    private void RefreshCounts()
    {
        if (binding || detail is null)
            return;

        var counts = ReadCounts();
        btnSubmitHandover.Enabled = false;
        if (counts is null)
        {
            lblVariance.Text = "Số tờ phải là số nguyên không âm.";
            lblCountedCashValue.Text = "—";
            return;
        }

        decimal counted = counts.Sum(count => (decimal)count.Quantity * count.Denomination);
        decimal difference = counted - detail.ExpectedCash;
        lblCountedCashValue.Text = AuditoriumSeat.FormatPrice(counted);
        string money = AuditoriumSeat.FormatPrice(Math.Abs(difference));
        lblVariance.Text = difference == 0 ? "Khớp quỹ · Chênh lệch 0 đ" :
            $"{(difference < 0 ? "Thiếu" : "Thừa")} {money}" +
            (string.IsNullOrWhiteSpace(txtHandoverNote.Text) ? " · Nhập lý do chênh lệch" : "");
        lblVariance.ForeColor = difference == 0 ? Color.FromArgb(21, 128, 61) : Color.FromArgb(146, 64, 14);
        btnSubmitHandover.Enabled = !busy && (difference == 0 || !string.IsNullOrWhiteSpace(txtHandoverNote.Text));
    }

    private PosShiftCount[]? ReadCounts()
    {
        var counts = new List<PosShiftCount>(denominations.Length);
        bool valid = true;
        foreach (var (value, input, amount) in denominations)
        {
            string text = input.Text.Trim();
            bool rowValid = int.TryParse(text.Length == 0 ? "0" : text, out int quantity) && quantity >= 0;
            amount.Text = rowValid ? AuditoriumSeat.FormatPrice((decimal)quantity * value) : "—";
            counts.Add(new(value, quantity));
            valid &= rowValid;
        }
        return valid ? counts.ToArray() : null;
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
        Size minimumSize = LogicalToDeviceUnits(new Size(800, 530));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void BtnBackToOverview_Click(object? sender, EventArgs e) =>
        BackRequested?.Invoke(this, EventArgs.Empty);
}
