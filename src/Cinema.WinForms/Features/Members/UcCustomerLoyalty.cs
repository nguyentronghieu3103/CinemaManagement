using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members
{
    public partial class UcCustomerLoyalty : UserControl
    {
        private const int PageSize = 100;
        private readonly InternalManagerApiClient? api;
        private readonly InternalPosApiClient? posApi;
        private readonly CancellationTokenSource lifetime = new();
        private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 400 };
        private static readonly string?[] TierFilterCodes = { null, "Silver", "Gold", "Diamond" };

        private readonly ComboBox cboTier = ManagerUi.FilterBox(150, "Tất cả hạng", "Bạc", "Vàng", "Kim cương");
        private ManagerLoyaltyRules? rules;

        public UcCustomerLoyalty()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal UcCustomerLoyalty(InternalManagerApiClient api, InternalPosApiClient? posApi = null) : this()
        {
            this.api = api;
            this.posApi = posApi;
            Load += async (_, _) =>
            {
                await LoadRulesAsync();
                await LoadMembersAsync();
            };
        }

        private void SetupRuntime()
        {
            UiTheme.StyleGrid(grid);
            grid.AllowUserToAddRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            colView.Text = "Xem Lịch Sử";
            colView.UseColumnTextForButtonValue = true;
            txtSearch.PlaceholderText = "Tìm tên, SĐT, mã thành viên…";
            grid.CellFormatting += (_, e) =>
            {
                if (e.ColumnIndex == colTier.Index && e.CellStyle is { } style)
                {
                    if (e.Value is "Vàng")
                    {
                        style.BackColor = UiTheme.Amber;
                        style.ForeColor = UiTheme.TextMain;
                    }
                    else if (e.Value is "Kim cương")
                    {
                        style.BackColor = UiTheme.Primary;
                        style.ForeColor = UiTheme.CardBg;
                    }
                }
            };

            // Tìm kiếm realtime có debounce để không gọi API theo từng phím.
            txtSearch.TextChanged += (_, _) => { searchDelay.Stop(); searchDelay.Start(); };
            searchDelay.Tick += async (_, _) => { searchDelay.Stop(); await LoadMembersAsync(); };

            // Lọc theo hạng thẻ (lọc tại máy chủ), đặt cạnh ô tìm kiếm.
            cboTier.Location = new Point(txtSearch.Right + 12, txtSearch.Top);
            pnlHeader.Controls.Add(cboTier);
            cboTier.SelectedIndexChanged += async (_, _) => await LoadMembersAsync();

            btnAdd.Click += async (_, __) =>
            {
                using var modal = new RegisterCustomerModal(posApi);
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    await LoadMembersAsync();
            };
            grid.CellContentClick += async (_, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == colView.Index && grid.Rows[e.RowIndex].Tag is ManagerMemberRow member)
                    await OpenDetailAsync(member);
            };
            grid.CellDoubleClick += async (_, e) =>
            {
                if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].Tag is ManagerMemberRow member)
                    await OpenDetailAsync(member);
            };

            Disposed += (_, _) =>
            {
                searchDelay.Dispose();
                lifetime.Cancel();
                lifetime.Dispose();
            };

            // Z-order: higher index docks first; Fill docks last (index 0)
            Controls.SetChildIndex(pnlHeader, 1);
            Controls.SetChildIndex(grid, 0);
        }

        private async Task LoadRulesAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () => rules = await api.GetLoyaltyRulesAsync(lifetime.Token),
                "Chưa tải được quy tắc tích điểm.");
        }

        private async Task LoadMembersAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                string? tier = TierFilterCodes[Math.Max(0, cboTier.SelectedIndex)];
                var page = await api.GetMembersAsync(txtSearch.Text.Trim(), tier, 1, PageSize, lifetime.Token);
                grid.Rows.Clear();
                foreach (var member in page.Items)
                {
                    int index = grid.Rows.Add(member.Code, member.IsActive ? member.Name : member.Name + " (ngừng)",
                        member.Phone, ManagerUi.Tier(member.Tier), ManagerUi.Money(member.TotalSpent),
                        ManagerUi.Number(member.EarnedPoints), ManagerUi.Number(member.RedeemedPoints),
                        ManagerUi.Number(member.SpendablePoints));
                    grid.Rows[index].Tag = member;
                }

                string shown = page.Total > page.Items.Count ? $"hiển thị {page.Items.Count}/{page.Total}" : $"{page.Total} thành viên";
                lblSubtitle.Text = rules is null
                    ? shown
                    : $"{shown} · Tích 1 điểm/{rules.AmountPerPoint:N0} đ tiền vé (Vàng ×{rules.GoldMultiplier}, Kim cương ×{rules.DiamondMultiplier}) · " +
                      $"Vàng từ {rules.GoldThreshold:N0}, Kim cương từ {rules.DiamondThreshold:N0} điểm hạng · " +
                      $"Đổi 1 vé miễn phí: {rules.RewardTicketPoints:N0} điểm";
                lblSubtitle.AutoSize = true;
            }, "Chưa tải được danh sách thành viên.");
        }

        private async Task OpenDetailAsync(ManagerMemberRow member)
        {
            if (api is null)
                return;
            using var modal = new CustomerDetailModal(api, member, rules);
            modal.ShowDialog(FindForm());
            if (modal.PointsChanged)
                await LoadMembersAsync();
        }
    }
}
