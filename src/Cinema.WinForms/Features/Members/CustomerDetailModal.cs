using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members
{
    /// <summary>Hồ sơ điểm của thành viên, lịch sử biến động điểm, sửa thông tin, mở lại hồ sơ và đổi điểm lấy vé.</summary>
    public partial class CustomerDetailModal : Form
    {
        private readonly string customerName;
        private readonly string tier;
        private readonly InternalManagerApiClient? api;
        private readonly ManagerMemberRow? member;
        private readonly ManagerLoyaltyRules? rules;
        private readonly CancellationTokenSource lifetime = new();
        private readonly Button btnEdit = UiTheme.SecondaryButton("Sửa thông tin");
        private readonly Button btnReactivate = UiTheme.PrimaryButton("Mở lại hồ sơ");
        private ManagerMemberDetail? detail;

        public CustomerDetailModal() : this(string.Empty, string.Empty)
        {
        }

        public CustomerDetailModal(string name, string tier)
        {
            this.customerName = name;
            this.tier = tier;
            InitializeComponent();
            SetupRuntime();
        }

        internal CustomerDetailModal(InternalManagerApiClient api, ManagerMemberRow member, ManagerLoyaltyRules? rules)
            : this(member.Name, member.Tier)
        {
            this.api = api;
            this.member = member;
            this.rules = rules;
            btnRedeem.Enabled = false;
            Load += async (_, _) => await LoadAsync();
        }

        internal bool MemberChanged { get; private set; }

        private void SetupRuntime()
        {
            Text = "Chi tiết khách - " + customerName;
            UiTheme.StyleGrid(gridHistory);
            gridHistory.AllowUserToAddRows = false;
            gridHistory.ReadOnly = true;
            colCode.HeaderText = "Mã đơn";
            colSeat.HeaderText = "Ghế / Diễn giải";
            colDate.HeaderText = "Thời gian";
            lblInfo.Text = $"Hạng thẻ: {ManagerUi.Tier(tier)}";
            lblPoint1Value.Text = lblPoint2Value.Text = lblPoint3Value.Text = "—";
            btnRedeem.Enabled = false;
            btnEdit.SetBounds(24, btnRedeem.Top, 140, btnRedeem.Height);
            btnReactivate.SetBounds(172, btnRedeem.Top, 140, btnRedeem.Height);
            btnEdit.Enabled = btnReactivate.Visible = false;
            btnEdit.Click += async (_, _) => await EditAsync();
            btnReactivate.Click += async (_, _) => await ReactivateAsync();
            Controls.AddRange([btnEdit, btnReactivate]);
            btnRedeem.Click += async (_, __) => await RedeemAsync();
            gridHistory.CellFormatting += (_, e) =>
            {
                if (e.ColumnIndex == colPoint.Index && e.Value is string value && e.CellStyle is { } style)
                    style.ForeColor = value.StartsWith('-') ? UiTheme.Danger : UiTheme.Success;
            };
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        }

        private async Task LoadAsync()
        {
            if (api is null || member is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                detail = await api.GetMemberAsync(member.Id, lifetime.Token);
                Render();
            }, "Chưa tải được hồ sơ thành viên.");
        }

        private void Render()
        {
            if (detail is null)
                return;
            var m = detail.Member;
            Text = $"Chi tiết thành viên - {m.Name} ({m.Code})" + (m.IsActive ? string.Empty : " - đang ngừng");
            btnEdit.Enabled = true;
            btnReactivate.Visible = !m.IsActive;
            lblInfo.Text = $"SĐT: {m.Phone}  |  Hạng thẻ: {ManagerUi.Tier(m.Tier)} ({ManagerUi.Number(m.TierPoints)} điểm hạng)  |  " +
                           $"Tổng chi tiêu: {ManagerUi.Money(m.TotalSpent)}  |  Quyền vé chưa dùng: {m.AvailableRewards}";
            lblPoint1Value.Text = ManagerUi.Number(m.EarnedPoints);
            lblPoint2Value.Text = ManagerUi.Number(m.RedeemedPoints);
            lblPoint3Value.Text = ManagerUi.Number(m.SpendablePoints);

            gridHistory.Rows.Clear();
            foreach (var entry in detail.History)
            {
                string description = entry.Seats is { Length: > 0 } seats ? seats : entry.Note ?? EntryName(entry.EntryType);
                gridHistory.Rows.Add(entry.OrderCode ?? EntryName(entry.EntryType), entry.Movie ?? "—", description,
                    ManagerUi.Money(entry.OrderTotal), entry.Time.ToString("dd/MM/yyyy HH:mm"),
                    (entry.SpendableDelta > 0 ? "+" : string.Empty) + ManagerUi.Number(entry.SpendableDelta));
            }

            long cost = rules?.RewardTicketPoints ?? 0;
            btnRedeem.Enabled = api is not null && m.IsActive && cost > 0 && m.SpendablePoints >= cost;
        }

        private static string EntryName(string type) => type switch
        {
            "Earn" => "Tích điểm",
            "Redeem" => "Dùng điểm",
            "Reverse" => "Thu hồi điểm (hoàn vé)",
            "Restore" => "Hoàn điểm",
            "Adjust" => "Điều chỉnh",
            _ => type
        };

        private async Task EditAsync()
        {
            if (api is null || detail is null)
                return;
            using var modal = new EditMemberModal(api, detail.Member);
            if (modal.ShowDialog(this) == DialogResult.OK)
            {
                MemberChanged = true;
                await LoadAsync();
            }
        }

        private async Task ReactivateAsync()
        {
            if (api is null || detail is null || MessageBox.Show(this,
                    $"Mở lại hồ sơ của {detail.Member.Name}? Hạng và {ManagerUi.Number(detail.Member.SpendablePoints)} điểm được giữ nguyên.",
                    "Mở lại hồ sơ", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (await ManagerUi.RunAsync(this, () => api.ReactivateMemberAsync(detail.Member.Id, lifetime.Token)))
            {
                MemberChanged = true;
                await LoadAsync();
            }
        }

        private async Task RedeemAsync()
        {
            if (api is null || detail is null || rules is null)
                return;
            using var modal = new RedeemTicketModal(api, detail.Member, rules);
            if (modal.ShowDialog(this) == DialogResult.OK)
            {
                MemberChanged = true;
                await LoadAsync();
            }
        }
    }
}
