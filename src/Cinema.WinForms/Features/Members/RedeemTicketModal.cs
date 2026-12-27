using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members
{
    /// <summary>
    /// Đổi điểm tiêu dùng lấy một quyền vé miễn phí (MemberReward) theo hạng hiện tại.
    /// Quyền vé không gắn suất cụ thể; số điểm cần đổi đọc từ cấu hình Loyalty của máy chủ.
    /// </summary>
    public partial class RedeemTicketModal : Form
    {
        private readonly InternalManagerApiClient? api;
        private readonly ManagerMemberRow? member;
        private readonly ManagerLoyaltyRules? rules;
        private readonly CancellationTokenSource lifetime = new();

        public RedeemTicketModal()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal RedeemTicketModal(InternalManagerApiClient api, ManagerMemberRow member, ManagerLoyaltyRules rules) : this()
        {
            this.api = api;
            this.member = member;
            this.rules = rules;
            Text = $"Đổi điểm - {member.Name}";
            cboMovie.Items.Add($"{member.Name} · {member.Phone} ({member.Code})");
            cboRoom.Items.Add($"{ManagerUi.Tier(member.Tier)} · đang có {ManagerUi.Number(member.SpendablePoints)} điểm");
            string validity = rules.RewardValidDays > 0 ? $", hạn dùng {rules.RewardValidDays} ngày" : string.Empty;
            cboSeat.Items.Add($"1 vé xem phim miễn phí - {ManagerUi.Number(rules.RewardTicketPoints)} điểm{validity}");
            cboMovie.SelectedIndex = cboRoom.SelectedIndex = cboSeat.SelectedIndex = 0;
            long remaining = member.SpendablePoints - rules.RewardTicketPoints;
            lblPrice.Text = remaining >= 0
                ? $"Giá thanh toán: 0 VNĐ · Điểm còn lại sau khi đổi: {ManagerUi.Number(remaining)}"
                : $"Chưa đủ điểm: cần thêm {ManagerUi.Number(-remaining)} điểm";
            btnOk.Enabled = remaining >= 0 && member.IsActive;
        }

        private void SetupRuntime()
        {
            lblMovie.Text = "Thành viên";
            lblRoom.Text = "Hạng thẻ & điểm hiện có";
            lblSeat.Text = "Quyền đổi";
            cboMovie.Enabled = cboRoom.Enabled = false;
            btnOk.Click += async (_, __) => await RedeemAsync();
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        }

        private async Task RedeemAsync()
        {
            if (api is null || member is null || rules is null)
            {
                Close();
                return;
            }

            if (MessageBox.Show(this, $"Trừ {ManagerUi.Number(rules.RewardTicketPoints)} điểm của {member.Name} để cấp 1 quyền vé miễn phí?",
                    "Đổi điểm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            btnOk.Enabled = false;
            ManagerRedeemResult? result = null;
            bool ok = await ManagerUi.RunAsync(this, async () =>
                result = await api.RedeemAsync(new ManagerRedeemInput(member.Id, null), lifetime.Token));
            if (ok && result is not null)
            {
                string expiry = result.ExpiresAt is { } at ? $" Hạn dùng đến {at:dd/MM/yyyy}." : string.Empty;
                MessageBox.Show(this, $"Đã cấp quyền vé #{result.RewardId}. Điểm còn lại: {ManagerUi.Number(result.SpendablePoints)}.{expiry}",
                    "Đổi điểm", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                btnOk.Enabled = true;
            }
        }
    }
}
