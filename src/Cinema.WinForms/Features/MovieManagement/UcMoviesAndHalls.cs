using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Features.AuditoriumManagement;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.MovieManagement
{
    public partial class UcMoviesAndHalls : UserControl
    {
        private const int PageSize = 50;
        private readonly InternalManagerApiClient? api;
        private readonly CancellationTokenSource lifetime = new();
        private readonly ComboBox cboStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        private readonly TextBox txtSearch = new() { Width = 200, PlaceholderText = "Tìm tên phim, thể loại…" };
        private readonly Button btnStatus = new() { Text = "Đổi trạng thái ▾", Size = new Size(140, 28) };
        private readonly Button btnPrev = new() { Text = "‹", Size = new Size(32, 28) };
        private readonly Button btnNext = new() { Text = "›", Size = new Size(32, 28) };
        private readonly ContextMenuStrip statusMenu = new();
        private readonly ToolTip pageTip = new();
        private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 400 };
        private ManagerAuditoriumRow[] rooms = Array.Empty<ManagerAuditoriumRow>();
        private int page = 1;
        private int total;

        public UcMoviesAndHalls()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal UcMoviesAndHalls(InternalManagerApiClient api) : this()
        {
            this.api = api;
            Load += async (_, _) =>
            {
                await LoadMoviesAsync();
                await LoadRoomsAsync();
            };
        }

        private void SetupRuntime()
        {
            UiTheme.StyleGrid(gridMovies);
            gridMovies.AllowUserToAddRows = false;
            gridMovies.ReadOnly = true;
            gridMovies.MultiSelect = false;
            gridMovies.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            // Ngày hạch toán không dùng cho danh mục phim: thay bằng bộ lọc trạng thái.
            lblDate.Text = "Trạng thái:";
            dtpDate.Visible = false;
            cboStatus.Items.AddRange(new object[] { "Tất cả", "Sắp chiếu", "Đang chiếu", "Ngừng chiếu" });
            cboStatus.SelectedIndex = 0;
            cboStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            cboStatus.Location = dtpDate.Location;
            Controls.Add(cboStatus);
            cboStatus.SelectedIndexChanged += async (_, _) => { page = 1; await LoadMoviesAsync(); };

            int headerRight = movieCard.Width - 12;
            btnNext.Anchor = btnPrev.Anchor = btnStatus.Anchor = txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNext.Location = new Point(headerRight - btnNext.Width, 8);
            btnPrev.Location = new Point(btnNext.Left - btnPrev.Width - 4, 8);
            btnStatus.Location = new Point(btnPrev.Left - btnStatus.Width - 12, 8);
            txtSearch.Location = new Point(btnStatus.Left - txtSearch.Width - 12, 10);
            movieCard.Controls.AddRange(new Control[] { txtSearch, btnStatus, btnPrev, btnNext });
            btnPrev.Click += async (_, _) => { if (page > 1) { page--; await LoadMoviesAsync(); } };
            btnNext.Click += async (_, _) => { if (page * PageSize < total) { page++; await LoadMoviesAsync(); } };

            // Tìm kiếm realtime có debounce 400ms.
            txtSearch.TextChanged += (_, _) => { searchDelay.Stop(); searchDelay.Start(); };
            searchDelay.Tick += async (_, _) => { searchDelay.Stop(); page = 1; await LoadMoviesAsync(); };

            foreach (string status in ManagerMovieStatus.All)
            {
                string value = status;
                statusMenu.Items.Add(ManagerMovieStatus.Display(value), null, async (_, _) => await ChangeStatusAsync(value));
            }
            btnStatus.Click += (_, _) => statusMenu.Show(btnStatus, new Point(0, btnStatus.Height));
            gridMovies.ContextMenuStrip = statusMenu;
            gridMovies.CellMouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                    gridMovies.CurrentCell = gridMovies.Rows[e.RowIndex].Cells[e.ColumnIndex >= 0 ? e.ColumnIndex : 0];
            };

            var hallButtons = new[] { btnHall1, btnHall2, btnHall3, btnHall4 };
            for (int i = 0; i < hallButtons.Length; i++)
            {
                int index = i;
                hallButtons[i].Click += async (_, _) => await OpenSeatMapAsync(index);
            }

            Disposed += (_, _) =>
            {
                searchDelay.Dispose();
                statusMenu.Dispose();
                pageTip.Dispose();
                lifetime.Cancel();
                lifetime.Dispose();
            };
            RenderRooms();
        }

        private string? SelectedStatusFilter => cboStatus.SelectedIndex switch
        {
            1 => ManagerMovieStatus.ComingSoon,
            2 => ManagerMovieStatus.NowShowing,
            3 => ManagerMovieStatus.Stopped,
            _ => null
        };

        private async Task LoadMoviesAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                var result = await api.GetMoviesAsync(SelectedStatusFilter, txtSearch.Text.Trim(), page, PageSize, lifetime.Token);
                total = result.Total;
                int? selected = (gridMovies.CurrentRow?.Tag as ManagerMovieRow)?.Id;
                gridMovies.Rows.Clear();
                foreach (var movie in result.Items)
                {
                    string license = movie.LicenseStart is { } start
                        ? $"{start:dd/MM/yyyy} ➔ {(movie.LicenseEnd is { } end ? end.ToString("dd/MM/yyyy") : "…")}"
                        : "Chưa có hợp đồng";
                    int index = gridMovies.Rows.Add($"M{movie.Id:D2}", movie.Title, $"{movie.DurationMinutes} phút",
                        movie.Genre, movie.AgeRating, license,
                        ManagerMovieStatus.Display(movie.ReleaseStatus));
                    gridMovies.Rows[index].Tag = movie;
                    if (movie.Id == selected)
                        gridMovies.CurrentCell = gridMovies.Rows[index].Cells[0];
                }

                int pages = Math.Max(1, (total + PageSize - 1) / PageSize);
                // Giữ nguyên tiêu đề theo thiết kế; số trang hiển thị qua chú thích nút chuyển trang.
                pageTip.SetToolTip(btnPrev, $"Trang {page}/{pages} · {total} phim");
                pageTip.SetToolTip(btnNext, $"Trang {page}/{pages} · {total} phim");
                btnPrev.Enabled = page > 1;
                btnNext.Enabled = page < pages;
            }, "Chưa tải được danh mục phim.");
        }

        private async Task ChangeStatusAsync(string status)
        {
            if (api is null || gridMovies.CurrentRow?.Tag is not ManagerMovieRow movie)
            {
                MessageBox.Show(FindForm(), "Hãy chọn một phim trong danh sách.", "Đổi trạng thái", MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (movie.ReleaseStatus == status)
                return;
            if (MessageBox.Show(FindForm(),
                    $"Chuyển \"{movie.Title}\" sang \"{ManagerMovieStatus.Display(status)}\"?", "Đổi trạng thái",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (await ManagerUi.RunAsync(this, () => api.UpdateMovieStatusAsync(movie.Id, status, lifetime.Token)))
                await LoadMoviesAsync();
        }

        private async Task LoadRoomsAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                rooms = await api.GetAuditoriumsAsync(lifetime.Token);
                RenderRooms();
            }, "Chưa tải được danh sách phòng chiếu.");
        }

        private void RenderRooms()
        {
            var cards = new[]
            {
                (hallCard1, lblHall1Name, lblHall1Type, lblHall1Seats, lblHall1Status, btnHall1),
                (hallCard2, lblHall2Name, lblHall2Type, lblHall2Seats, lblHall2Status, btnHall2),
                (hallCard3, lblHall3Name, lblHall3Type, lblHall3Seats, lblHall3Status, btnHall3),
                (hallCard4, lblHall4Name, lblHall4Type, lblHall4Seats, lblHall4Status, btnHall4)
            };
            for (int i = 0; i < cards.Length; i++)
            {
                var (card, name, type, seats, status, button) = cards[i];
                if (i >= rooms.Length)
                {
                    card.Visible = false;
                    continue;
                }

                var room = rooms[i];
                card.Visible = true;
                name.Text = room.Name;
                type.Text = $"Màn hình: {room.ScreenType} · {room.Rows} hàng × {room.Columns} cột";
                type.AutoSize = true;
                seats.Text = $"{room.Seats - room.Locked} ghế bán được · Thường {room.Standard} · VIP {room.Vip} · Đôi {room.Sweetbox}";
                seats.AutoSize = true;
                status.Text = room.IsActive
                    ? (room.Locked > 0 ? $"Đang hoạt động · {room.Locked} ghế khóa" : "Đang hoạt động")
                    : "Tạm ngưng";
                status.ForeColor = room.IsActive ? UiTheme.Success : UiTheme.Danger;
                status.AutoSize = true;
                button.Enabled = api is not null;
            }

            lblHalls.Text = rooms.Length > cards.Length
                ? $"Phòng chiếu & Sơ đồ ghế (hiển thị {cards.Length}/{rooms.Length} phòng)"
                : "Danh sách phòng vật lý & Sơ đồ ghế";
            lblHalls.AutoSize = true;
        }

        private async Task OpenSeatMapAsync(int index)
        {
            if (api is null || index >= rooms.Length)
                return;
            using (var modal = new SeatMapModal(api, rooms[index].Id, rooms[index].Name))
                modal.ShowDialog(FindForm());
            await LoadRoomsAsync();
        }
    }
}
