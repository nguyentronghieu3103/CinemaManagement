using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.Members;

public partial class MemberDetailsView : UserControl
{
    private PosMemberProfile? member;
    internal PosMemberProfile? ActiveMember => member;
    private bool purchases;
    private int page = 1;
    private readonly Label lblAiInsight = new()
    {
        Dock = DockStyle.Top,
        BackColor = Color.FromArgb(239, 246, 255),
        ForeColor = Color.FromArgb(30, 64, 175),
        Font = new Font("Segoe UI", 9F, FontStyle.Regular),
        Padding = new Padding(16, 8, 16, 8),
        AutoSize = false,
        Height = 44,
        TextAlign = ContentAlignment.MiddleLeft,
        Visible = false
    };

    public MemberDetailsView()
    {
        InitializeComponent();
        Controls.Add(lblAiInsight);
        btnPreviousPage.Click += (_, _) => RequestHistory(page - 1);
        btnNextPage.Click += (_, _) => RequestHistory(page + 1);
        lblPointTableChangeHeader.Text = "Điểm khả dụng";
        lblPointTableBalanceHeader.Text = "Điểm nâng hạng";
        layoutBrand.ColumnStyles[2].Width = 140F;
        lblMemberCode.AutoSize = true;
        lblMemberCode.Padding = new Padding(6, 3, 6, 3);
        lblTier.AutoSize = true;
        lblTier.Padding = new Padding(8, 2, 8, 2);
        lblStatusValue.AutoSize = true;
        lblStatusValue.Padding = new Padding(8, 3, 8, 3);
        pnlBarcode.Hide();
        lblBarcodeHint.Hide();
    }

    internal event EventHandler? BackRequested;
    internal event Action<PosMemberProfile>? EditRequested;
    internal event Action<int, bool, int>? HistoryRequested;

    internal void ShowFor(PosMemberProfile profile)
    {
        member = profile;
        lblTitle.Text = $"Hồ sơ thành viên: {profile.FullName}";
        lblMemberCode.Text = profile.Code;
        lblMemberName.Text = lblFullNameValue.Text = profile.FullName;
        lblPhoneValue.Text = profile.Phone;
        lblBirthDateValue.Text = profile.BirthDate?.ToString("dd/MM/yyyy") ?? "—";
        lblPoints.Text = profile.SpendablePoints.ToString("N0");
        lblTier.Text = profile.Tier switch
        {
            "Diamond" => "KIM CƯƠNG",
            "Gold" => "VÀNG",
            "Silver" => "BẠC",
            _ => profile.Tier.ToUpperInvariant()
        };
        (lblTier.BackColor, lblTier.ForeColor) = profile.Tier switch
        {
            "Gold" => (Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14)),
            "Diamond" => (Color.FromArgb(237, 233, 254), Color.FromArgb(91, 33, 182)),
            _ => (Color.FromArgb(226, 232, 240), Color.FromArgb(51, 65, 85))
        };
        lblGenderValue.Text = profile.Gender switch { "Male" => "Nam", "Female" => "Nữ", "Other" => "Khác", _ => "—" };
        lblEmailValue.Text = profile.Email ?? "—";
        lblJoinDateValue.Text = profile.JoinedAt.ToString("dd/MM/yyyy");
        lblStatusValue.Text = profile.IsActive ? "Đang hoạt động" : "Ngừng hoạt động";
        lblStatusValue.BackColor = profile.IsActive ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
        lblStatusValue.ForeColor = profile.IsActive ? Color.FromArgb(22, 101, 52) : Color.FromArgb(100, 116, 139);
        long target = profile.Tier == "Silver" ? PosMemberPolicy.GoldThreshold : PosMemberPolicy.DiamondThreshold;
        float percent = (float)Math.Clamp(100m * profile.TierPoints / target, 0, 100);
        layoutProgress.ColumnStyles[0].Width = percent;
        layoutProgress.ColumnStyles[1].Width = 100 - percent;
        lblProgressValue.Text = $"{percent:0}%";
        lblProgressHint.Text = profile.Tier == "Diamond" ? $"{profile.TierPoints:N0} điểm nâng hạng" :
            $"{profile.TierPoints:N0}/{target:N0} điểm nâng hạng";
        lblAiInsight.Text = BuildMemberInsight(profile);
        lblAiInsight.Visible = true;
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    private static string BuildMemberInsight(PosMemberProfile profile)
    {
        string tierPart = profile.Tier switch
        {
            "Diamond" => "Hội viên hạng cao nhất Kim Cương (tích điểm 1,5x).",
            "Gold" => $"Hạng Vàng (tích 1,2x) — còn thiếu {Math.Max(0, PosMemberPolicy.DiamondThreshold - profile.TierPoints):N0} điểm hạng lên Kim Cương.",
            _ => $"Hạng Bạc (tích 1x) — còn thiếu {Math.Max(0, PosMemberPolicy.GoldThreshold - profile.TierPoints):N0} điểm hạng lên Vàng (1,2x)."
        };

        long usablePoints = (profile.SpendablePoints / PosMemberPolicy.PointsPerDiscount) * PosMemberPolicy.PointsPerDiscount;
        decimal maxDiscount = PosMemberPolicy.GetDiscount(usablePoints);
        string redeemPart = usablePoints >= 1000
            ? $"Đang có {profile.SpendablePoints:N0} điểm khả dụng — đủ đổi vé 2D miễn phí hoặc giảm tới {maxDiscount:N0}đ."
            : usablePoints > 0
                ? $"Đang có {profile.SpendablePoints:N0} điểm khả dụng — có thể trừ trực tiếp {maxDiscount:N0}đ ở bước Thanh toán."
                : $"Đang có {profile.SpendablePoints:N0} điểm khả dụng (cần từ {PosMemberPolicy.PointsPerDiscount} điểm để trừ tiền vé).";

        return $"✨ AI Tóm tắt quyền lợi: {tierPart} {redeemPart}";
    }

    internal void RequestHistory(int pageNumber = 1)
    {
        if (member is { } profile)
            HistoryRequested?.Invoke(profile.MemberId, purchases, pageNumber);
    }

    internal void ShowHistoryMessage(string message)
    {
        pnlPointTable.Hide();
        pnlPurchaseTable.Hide();
        lblEmptyHistory.Text = message;
        lblEmptyHistory.Show();
        lblTransactionCount.Text = string.Empty;
        lblCurrentPage.Text = "—";
        btnPreviousPage.Enabled = btnNextPage.Enabled = false;
    }

    internal void ShowHistoryPage(PosMemberActivityPage result)
    {
        if (result.Entries.Count == 0)
        {
            ShowHistoryMessage("Thành viên chưa có giao dịch.");
            return;
        }
        var table = purchases ? layoutPurchaseTable : layoutPointTable;
        for (int row = 1; row < table.RowCount; row++)
        {
            var entry = result.Entries.ElementAtOrDefault(row - 1);
            bool manualAdjust = entry is not null && entry.OrderCode is null && entry.Type == "Adjust";
            string[] values = entry is null ? [] :
                [entry.OccurredAt.ToString("dd/MM/yyyy HH:mm"),
                    entry.OrderCode ?? (manualAdjust ? "Không qua HĐ" : "—"),
                    ActivityCaption(entry.Type),
                    entry.OrderTotal is decimal total ? $"{total:N0} đ" : (manualAdjust ? "0 đ (điều chỉnh)" : "—"),
                    entry.SpendableDelta.ToString("+#,0;-#,0;0"), entry.TierDelta.ToString("+#,0;-#,0;0")];
            for (int column = 0; column < table.ColumnCount; column++)
                if (table.GetControlFromPosition(column, row) is Label cell)
                    cell.Text = values.ElementAtOrDefault(column) ?? string.Empty;
        }
        lblEmptyHistory.Hide();
        pnlPointTable.Visible = !purchases;
        pnlPurchaseTable.Visible = purchases;
        page = result.Page;
        lblTransactionCount.Text = $"{result.Total} giao dịch";
        lblCurrentPage.Text = $"{page}/{result.PageCount}";
        btnPreviousPage.Enabled = page > 1;
        btnNextPage.Enabled = page < result.PageCount;
    }

    private static string ActivityCaption(string type) => type switch
    {
        "Earn" => "Tích điểm", "Redeem" => "Dùng điểm", "Reverse" => "Đảo điểm thưởng",
        "Restore" => "Hoàn điểm", "Adjust" => "Điều chỉnh điểm (thủ công)",
        "Paid" => "Đã thanh toán", "Refunded" => "Đã hoàn tiền", _ => type
    };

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
        Size minimumSize = LogicalToDeviceUnits(new Size(828, 514));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void SelectHistory(bool showPurchases)
    {
        purchases = showPurchases;
        StyleTab(btnPointHistory, !purchases);
        StyleTab(btnPurchaseHistory, purchases);
        RequestHistory();
    }

    private static void StyleTab(Button button, bool selected)
    {
        button.BackColor = selected ? Color.FromArgb(37, 99, 235) : Color.White;
        button.ForeColor = selected ? Color.White : Color.FromArgb(15, 23, 42);
        button.FlatAppearance.BorderSize = selected ? 0 : 1;
    }

    private void BtnPointHistory_Click(object? sender, EventArgs e) => SelectHistory(showPurchases: false);
    private void BtnPurchaseHistory_Click(object? sender, EventArgs e) => SelectHistory(showPurchases: true);
    private void BtnBack_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);

    private void BtnEdit_Click(object? sender, EventArgs e)
    {
        if (member is { } profile)
            EditRequested?.Invoke(profile);
    }
}
