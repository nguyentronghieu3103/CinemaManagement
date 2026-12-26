using System;
using System.Windows.Forms;
using Cinema.Shared;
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
        private readonly Button btnStop = new() { Text = "Ngừng chiếu sớm", Visible = false, Size = new Size(170, 28) };
        private readonly DataGridViewTextBoxColumn colUpcoming = new() { HeaderText = "Suất Còn", Name = "colUpcoming", ReadOnly = true, FillWeight = 60F };
        private readonly Button btnPrev = new() { Text = "‹", Size = new Size(32, 28) };
        private readonly Button btnNext = new() { Text = "›", Size = new Size(32, 28) };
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
            gridMovies.Columns.Add(colUpcoming);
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
            btnNext.Anchor = btnPrev.Anchor = btnStop.Anchor = txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNext.Location = new Point(headerRight - btnNext.Width, 8);
            btnPrev.Location = new Point(btnNext.Left - btnPrev.Width - 4, 8);
            txtSearch.Location = new Point(btnPrev.Left - txtSearch.Width - 12, 10);
            btnStop.Location = new Point(txtSearch.Left - btnStop.Width - 12, 8);
            movieCard.Controls.AddRange(new Control[] { txtSearch, btnStop, btnPrev, btnNext });
            btnPrev.Click += async (_, _) => { if (page > 1) { page--; await LoadMoviesAsync(); } };
            btnNext.Click += async (_, _) => { if (page * PageSize < total) { page++; await LoadMoviesAsync(); } };

            // Tìm kiếm realtime có debounce 400ms.
            txtSearch.TextChanged += (_, _) => { searchDelay.Stop(); searchDelay.Start(); };
            searchDelay.Tick += async (_, _) => { searchDelay.Stop(); page = 1; await LoadMoviesAsync(); };

            btnStop.Click += async (_, _) =>
            {
                if (gridMovies.CurrentRow?.Tag is ManagerMovieRow { UpcomingShowtimes: > 0 } movie)
                    await OpenUpcomingAsync(movie);
                else
                    await ToggleStoppedAsync();
            };
            gridMovies.CurrentCellChanged += (_, _) => UpdateStopButton();

            tlpHalls.SizeChanged += (_, _) =>
            {
                if (tlpHalls.ColumnCount != RoomColumns)
                    ArrangeRoomCards();
            };

            Disposed += (_, _) =>
            {
                searchDelay.Dispose();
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
                        ManagerMovieStatus.Display(movie.ReleaseStatus), movie.UpcomingShowtimes);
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
                UpdateStopButton();
            }, "Chưa tải được danh mục phim.");
        }

        /// <summary>Sắp chiếu / Đang chiếu tự tính theo ngày; Quản lý chỉ ngừng sớm hoặc cho chiếu lại.</summary>
        private void UpdateStopButton()
        {
            var movie = gridMovies.CurrentRow?.Tag as ManagerMovieRow;
            // Còn suất thì phải xử lý suất trước; hết suất mới ngừng sớm được. Chiếu lại chỉ hiện khi còn được phép chiếu.
            if (movie is { UpcomingShowtimes: > 0 })
            {
                btnStop.Text = $"Xem suất còn lại ({movie.UpcomingShowtimes})";
                btnStop.Visible = true;
                return;
            }
            bool stopped = movie?.ReleaseStatus == ManagerMovieStatus.Stopped;
            btnStop.Text = stopped ? "Chiếu lại" : "Ngừng chiếu sớm";
            btnStop.Visible = movie is not null && (!stopped ||
                !(movie.LicenseEnd < CinemaLocalTime.DateOf(DateTime.UtcNow)) &&
                movie.LicenseStatus is not (AdminLicenseStatus.Suspended or AdminLicenseStatus.Withdrawn));
        }

        private async Task OpenUpcomingAsync(ManagerMovieRow movie)
        {
            if (api is null)
                return;
            using (var modal = new UpcomingShowtimesModal(api, movie))
                modal.ShowDialog(FindForm());
            await LoadMoviesAsync();
        }

        private async Task ToggleStoppedAsync()
        {
            if (api is null || gridMovies.CurrentRow?.Tag is not ManagerMovieRow movie)
                return;

            bool stop = movie.ReleaseStatus != ManagerMovieStatus.Stopped;
            if (MessageBox.Show(FindForm(),
                    stop ? $"Ngừng chiếu sớm phim \"{movie.Title}\"?" : $"Cho phim \"{movie.Title}\" chiếu lại?",
                    stop ? "Ngừng chiếu sớm" : "Chiếu lại", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (await ManagerUi.RunAsync(this, () => api.SetMovieStoppedAsync(movie.Id, stop, lifetime.Token)))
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

        private int RoomColumns => Math.Clamp(tlpHalls.ClientSize.Width / LogicalToDeviceUnits(230), 1, 4);

        private void RenderRooms()
        {
            tlpHalls.SuspendLayout();
            try
            {
                while (tlpHalls.Controls.Count > 0)
                    tlpHalls.Controls[0].Dispose();
                int columns = RoomColumns;
                tlpHalls.ColumnCount = columns;
                tlpHalls.RowCount = (rooms.Length + columns - 1) / columns;
                for (int i = 0; i < rooms.Length; i++)
                    tlpHalls.Controls.Add(CreateRoomCard(rooms[i]), i % columns, i / columns);
                ArrangeRoomCards();
            }
            finally
            {
                tlpHalls.ResumeLayout();
            }

            lblHalls.UseMnemonic = false;
            lblHalls.Text = $"Phòng chiếu & Sơ đồ ghế ({rooms.Length} phòng)";
        }

        private void ArrangeRoomCards()
        {
            int columns = RoomColumns;
            int rows = (tlpHalls.Controls.Count + columns - 1) / columns;
            int rowHeight = LogicalToDeviceUnits(182);
            tlpHalls.SuspendLayout();
            try
            {
                tlpHalls.ColumnCount = columns;
                tlpHalls.RowCount = rows;
                tlpHalls.ColumnStyles.Clear();
                tlpHalls.RowStyles.Clear();
                for (int i = 0; i < columns; i++)
                    tlpHalls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
                for (int i = 0; i < rows; i++)
                    tlpHalls.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
                for (int i = 0; i < tlpHalls.Controls.Count; i++)
                {
                    var card = tlpHalls.Controls[i];
                    tlpHalls.SetCellPosition(card, new TableLayoutPanelCellPosition(i % columns, i / columns));
                    card.Margin = new Padding(0, 0, i % columns == columns - 1 ? 0 : LogicalToDeviceUnits(12),
                        LogicalToDeviceUnits(12));
                }
                tlpHalls.Height = rows * rowHeight;
            }
            finally
            {
                tlpHalls.ResumeLayout();
            }
        }

        private TableLayoutPanel CreateRoomCard(ManagerAuditoriumRow room)
        {
            var card = new TableLayoutPanel
            {
                BackColor = UiTheme.CardBg, Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                Padding = new Padding(LogicalToDeviceUnits(12))
            };
            card.Paint += UiTheme.DrawCardBorder;
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 4; i++)
                card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            card.Controls.Add(new Label
            {
                Text = room.Name, Font = UiTheme.H2, AutoSize = true, UseMnemonic = false, ForeColor = UiTheme.TextMain
            }, 0, 0);
            card.Controls.Add(UiTheme.Muted($"Màn hình: {room.ScreenType} · {room.Rows} hàng × {room.Columns} cột"), 0, 1);
            card.Controls.Add(UiTheme.Muted($"Thường {room.Standard} · VIP {room.Vip} · Đôi {room.Sweetbox}"), 0, 2);
            string status = room.IsActive
                ? $"Đang hoạt động · {room.Seats - room.Locked} ghế bán được"
                : "Tạm ngưng";
            card.Controls.Add(new Label
            {
                Text = status, AutoSize = true, Font = UiTheme.H3,
                ForeColor = room.IsActive ? UiTheme.Success : UiTheme.Danger
            }, 0, 3);

            var button = UiTheme.SecondaryButton("Mở sơ đồ ghế");
            button.Height = LogicalToDeviceUnits(36);
            button.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            button.Enabled = api is not null;
            button.Click += async (_, _) => await OpenSeatMapAsync(room);
            card.Controls.Add(button, 0, 4);
            return card;
        }

        private async Task OpenSeatMapAsync(ManagerAuditoriumRow room)
        {
            if (api is null)
                return;
            using (var modal = new SeatMapModal(api, room.Id, room.Name))
                modal.ShowDialog(FindForm());
            await LoadRoomsAsync();
        }
    }
}
