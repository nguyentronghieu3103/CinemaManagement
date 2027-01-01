using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.PosAi;

internal sealed class PosAiQuickOrderBar : UserControl
{
    private static readonly Color AccentSurface = ColorTranslator.FromHtml("#EFF6FF");
    private static readonly Color AccentBorder = ColorTranslator.FromHtml("#BFDBFE");
    private static readonly Color BadgeBg = ColorTranslator.FromHtml("#2563EB");

    private readonly TextBox txtPrompt;
    private readonly Button btnRun;
    private readonly Label lblStatus;
    private bool busy;

    internal event Action<string>? QuickOrderSubmitted;
    internal event EventHandler? PreferredHeightChanged;

    internal int PreferredBarHeight => LogicalToDeviceUnits(lblStatus.Visible ? 78 : 54);

    internal PosAiQuickOrderBar()
    {
        BackColor = AccentSurface;
        Dock = DockStyle.Top;
        Padding = new Padding(10, 8, 10, 8);
        Margin = new Padding(0, 0, 0, 6);
        Height = LogicalToDeviceUnits(54);
        Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, ClientRectangle, AccentBorder, ButtonBorderStyle.Solid);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(36)));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(128)));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblBadge = new Label
        {
            Text = "✨ AI Bán vé nhanh",
            AutoSize = true,
            BackColor = BadgeBg,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Padding = new Padding(9, 6, 9, 6),
            Margin = new Padding(0, 3, 10, 3),
            TextAlign = ContentAlignment.MiddleCenter
        };

        txtPrompt = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10F, FontStyle.Regular),
            Margin = new Padding(0, 5, 10, 3),
            PlaceholderText = "VD: 2 ghế VIP phim Coco tối nay + 1 combo · hoặc 3 ghế liền nhau phim hoạt hình...",
            AccessibleName = "Lệnh bán vé nhanh AI"
        };
        txtPrompt.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Submit();
            }
        };

        btnRun = UiTheme.PrimaryButton("Chọn nhanh");
        btnRun.Dock = DockStyle.Fill;
        btnRun.Margin = new Padding(0, 2, 0, 2);
        btnRun.Click += (_, _) => Submit();

        lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = LogicalToDeviceUnits(22),
            Font = UiTheme.Small,
            ForeColor = UiTheme.TextMuted,
            Margin = new Padding(2, 4, 2, 0),
            Visible = false,
            TextAlign = ContentAlignment.MiddleLeft
        };

        row.Controls.Add(lblBadge, 0, 0);
        row.Controls.Add(txtPrompt, 1, 0);
        row.Controls.Add(btnRun, 2, 0);

        root.Controls.Add(row, 0, 0);
        root.Controls.Add(lblStatus, 0, 1);
        Controls.Add(root);
    }

    internal void SetState(bool isBusy, string? message = null, bool isError = false)
    {
        busy = isBusy;
        txtPrompt.Enabled = !isBusy;
        btnRun.Enabled = !isBusy;
        btnRun.Text = isBusy ? "Đang chọn…" : "Chọn nhanh";

        bool hasMsg = !string.IsNullOrWhiteSpace(message);
        lblStatus.Text = message ?? string.Empty;
        lblStatus.ForeColor = isError ? UiTheme.Danger : UiTheme.Primary;
        if (lblStatus.Visible != hasMsg)
        {
            lblStatus.Visible = hasMsg;
            Height = PreferredBarHeight;
            PreferredHeightChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal void ClearPrompt()
    {
        txtPrompt.Text = string.Empty;
        SetState(false, null);
    }

    private void Submit()
    {
        if (busy)
            return;

        string prompt = txtPrompt.Text.Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            SetState(false, "Nhập yêu cầu của khách trước khi bấm Chọn nhanh.", isError: true);
            txtPrompt.Focus();
            return;
        }

        QuickOrderSubmitted?.Invoke(prompt);
    }
}
