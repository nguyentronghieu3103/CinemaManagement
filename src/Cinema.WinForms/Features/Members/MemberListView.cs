using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.Members;

public partial class MemberListView : UserControl
{
    private readonly DataGridView membersGrid = new()
    {
        Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        BackgroundColor = Color.White, BorderStyle = BorderStyle.None
    };
    private readonly Label emptyMessage = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.White,
        ForeColor = Color.FromArgb(71, 85, 105)
    };
    private IReadOnlyList<PosMemberProfile> entries = [];
    private int page = 1;

    public MemberListView()
    {
        InitializeComponent();
        cmbTierFilter.SelectedIndex = 0;
        cmbStatusFilter.SelectedIndex = 0;
        cmbPageSize.SelectedIndex = 0;
        layoutMemberTable.Hide();
        pnlMemberTable.Controls.Add(membersGrid);
        pnlMemberTable.Controls.Add(emptyMessage);
        foreach (var column in new[] { ("Mã TV", 98F), ("Họ và tên", 145F), ("Số điện thoại", 90F),
                     ("Ngày sinh", 72F), ("Hạng", 58F), ("Điểm khả dụng", 72F) })
            membersGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = column.Item1,
                FillWeight = column.Item2, SortMode = DataGridViewColumnSortMode.NotSortable });
        membersGrid.Columns.Add(new DataGridViewButtonColumn { Text = "Xem chi tiết", UseColumnTextForButtonValue = true,
            FillWeight = 78F });
        membersGrid.Columns.Add(new DataGridViewButtonColumn { Text = "Sửa", UseColumnTextForButtonValue = true,
            FillWeight = 48F });
        membersGrid.CellContentClick += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= entries.Count)
                return;
            if (e.ColumnIndex == 6)
                DetailsRequested?.Invoke(entries[e.RowIndex]);
            if (e.ColumnIndex == 7)
                EditRequested?.Invoke(entries[e.RowIndex]);
        };

        txtMemberSearch.PlaceholderText = "Tìm theo mã, số điện thoại hoặc họ tên";
        txtMemberSearch.TextChanged += (_, _) => RequestPage(1, debounce: true);
        cmbTierFilter.SelectedIndexChanged += (_, _) => RequestPage(1);
        cmbStatusFilter.SelectedIndexChanged += (_, _) => RequestPage(1);
        cmbPageSize.SelectedIndexChanged += (_, _) => RequestPage(1);
        btnPreviousPage.Click += (_, _) => RequestPage(page - 1);
        btnNextPage.Click += (_, _) => RequestPage(page + 1);
        btnPage2.Hide();
        btnPage3.Hide();
        lblPageGap.Hide();
        btnPage16.Hide();
        btnPage1.Enabled = false;
    }

    internal event Action<PosMemberProfile>? DetailsRequested;
    internal event Action<PosMemberProfile>? EditRequested;
    internal event EventHandler? RegistrationRequested;
    internal event Action<string, string?, bool?, int, int, bool>? PageRequested;

    internal void RequestPage(int pageNumber, bool debounce = false) =>
        PageRequested?.Invoke(txtMemberSearch.Text.Trim(),
            cmbTierFilter.SelectedIndex > 0 ? cmbTierFilter.Text : null,
            cmbStatusFilter.SelectedIndex switch { 1 => true, 2 => false, _ => null },
            pageNumber, (cmbPageSize.SelectedIndex + 1) * 8, debounce);

    internal void ShowMessage(string message)
    {
        entries = [];
        membersGrid.Rows.Clear();
        membersGrid.Hide();
        emptyMessage.Text = message;
        emptyMessage.Show();
        btnPreviousPage.Enabled = btnNextPage.Enabled = false;
        btnPage1.Text = "—";
        lblMemberCount.Text = string.Empty;
    }

    internal void ShowPage(PosMemberPage result)
    {
        if (result.Entries.Count == 0)
        {
            ShowMessage("Không tìm thấy thành viên phù hợp.");
            return;
        }
        entries = result.Entries;
        membersGrid.Rows.Clear();
        foreach (var item in entries)
            membersGrid.Rows.Add(item.Code, item.IsActive ? item.FullName : item.FullName + " (ngừng)", item.Phone, item.BirthDate?.ToString("dd/MM/yyyy") ?? "—",
                item.Tier, item.SpendablePoints.ToString("N0"));
        membersGrid.ClearSelection();
        emptyMessage.Hide();
        membersGrid.Show();
        page = result.Page;
        btnPage1.Text = page.ToString();
        btnPreviousPage.Enabled = page > 1;
        btnNextPage.Enabled = page < result.PageCount;
        lblMemberCount.Text = $"{result.Total} thành viên · Trang {page}/{result.PageCount}";
    }

    internal bool HandleShortcut(Keys keyData)
    {
        if (!Visible || keyData != Keys.F2)
        {
            return false;
        }

        btnAddMember.PerformClick();
        return true;
    }

    private void BtnAddMember_Click(object? sender, EventArgs e) =>
        RegistrationRequested?.Invoke(this, EventArgs.Empty);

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
        Size minimumSize = LogicalToDeviceUnits(new Size(808, 490));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }
}
