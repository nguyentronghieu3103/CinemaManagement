using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members
{
    public partial class UcCustomerLoyalty : UserControl
    {
        private const int PageSize = 15;
        private readonly InternalManagerApiClient? api;
        private readonly InternalPosApiClient? posApi;
        private readonly CancellationTokenSource lifetime = new();
        private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 400 };
        private static readonly string?[] TierFilterCodes = { null, "Silver", "Gold", "Diamond" };

        private readonly ComboBox cboTier = ManagerUi.FilterBox(150, "Tất cả hạng", "Bạc", "Vàng", "Kim cương");
        private readonly Label lblPage = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Body, Margin = new Padding(8, 8, 8, 0) };
        private readonly Button btnPrev = PagerButton("‹ Trước");
        private readonly Button btnNext = PagerButton("Sau ›");
        private ManagerLoyaltyRules? rules;
        private int page = 1;
        private int totalPages = 1;
        private int loadVersion;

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
                await LoadMembersAsync(page);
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
            searchDelay.Tick += async (_, _) => { searchDelay.Stop(); await LoadMembersAsync(1); };

            // Lọc theo hạng thẻ (lọc tại máy chủ), đặt cạnh ô tìm kiếm.
            cboTier.Location = new Point(txtSearch.Right + 12, txtSearch.Top);
            pnlHeader.Controls.Add(cboTier);
            cboTier.SelectedIndexChanged += async (_, _) => await LoadMembersAsync(1);

            // Thanh chuyển trang dưới bảng, cùng kiểu với màn Danh mục phim.
            var pager = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
            pager.Controls.AddRange([btnNext, lblPage, btnPrev]);
            Controls.Add(pager);
            btnPrev.Click += async (_, _) => { if (page > 1) await LoadMembersAsync(page - 1); };
            btnNext.Click += async (_, _) => { if (page < totalPages) await LoadMembersAsync(page + 1); };

            btnAdd.Click += async (_, __) =>
            {
                using var modal = new RegisterCustomerModal(posApi);
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    await LoadMembersAsync(page);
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
            Controls.SetChildIndex(grid, 0);
            Controls.SetChildIndex(pager, 1);
            Controls.SetChildIndex(pnlHeader, 2);
        }

        private static Button PagerButton(string text)
        {
            var button = UiTheme.SecondaryButton(text);
            button.Width = 96;
            button.Height = 34;
            button.Margin = Padding.Empty;
            button.Enabled = false;
            return button;
        }

        private async Task LoadRulesAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () => rules = await api.GetLoyaltyRulesAsync(lifetime.Token),
                "Chưa tải được quy tắc tích điểm.");
        }

        private async Task LoadMembersAsync(int targetPage)
        {
            if (api is null)
                return;
            int version = ++loadVersion;
            await ManagerUi.RunAsync(this, async () =>
            {
                string? tier = TierFilterCodes[Math.Max(0, cboTier.SelectedIndex)];
                string search = txtSearch.Text.Trim();
                var result = await api.GetMembersAsync(search, tier, targetPage, PageSize, lifetime.Token);
                int pages = Math.Max(1, (result.Total + PageSize - 1) / PageSize);
                if (targetPage > pages)
                {
                    // Danh sách vừa ngắn lại: lùi về trang cuối còn dữ liệu.
                    targetPage = pages;
                    result = await api.GetMembersAsync(search, tier, targetPage, PageSize, lifetime.Token);
                }
                // Bỏ kết quả cũ nếu người dùng đã tìm, lọc hoặc chuyển trang tiếp.
                if (version != loadVersion)
                    return;

                page = targetPage;
                totalPages = pages;
                lblPage.Text = $"Trang {page}/{totalPages}";
                btnPrev.Enabled = page > 1;
                btnNext.Enabled = page < totalPages;
                grid.Rows.Clear();
                foreach (var member in result.Items)
                {
                    int index = grid.Rows.Add(member.Code, member.IsActive ? member.Name : member.Name + " (ngừng)",
                        member.Phone, ManagerUi.Tier(member.Tier), ManagerUi.Money(member.TotalSpent),
                        ManagerUi.Number(member.EarnedPoints), ManagerUi.Number(member.RedeemedPoints),
                        ManagerUi.Number(member.SpendablePoints));
                    grid.Rows[index].Tag = member;
                }

                string shown = $"{result.Total} thành viên";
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
            if (modal.MemberChanged)
                await LoadMembersAsync(page);
        }
    }
}
