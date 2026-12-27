using System;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Features.Pricing;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShowtimeManagement
{
    public partial class UcScheduleCoordinator : UserControl
    {
        // Khung giờ mặc định 08:00 đến 02:00 hôm sau, tự nới theo suất sớm nhất và trễ nhất trong ngày.
        private const int DefaultFirstHour = 8;
        private const int DefaultLastHour = 26;
        private const int TimelineHeaderHeight = 30;
        private const int TimelineRowHeight = 64;
        private readonly InternalManagerApiClient? api;
        private readonly CancellationTokenSource lifetime = new();
        private readonly DataGridViewTextBoxColumn colStatus = new() { HeaderText = "Trạng Thái", Name = "colStatus", ReadOnly = true };
        private readonly DataGridViewTextBoxColumn colSold = new() { HeaderText = "Đã Bán", Name = "colSold", ReadOnly = true };
        private readonly Button btnOpenSale = new() { Text = "Mở bán", Size = new Size(96, 36) };
        private readonly Button btnCloseSale = new() { Text = "Dừng bán", Size = new Size(96, 36) };
        private readonly Button btnCancel = new() { Text = "Hủy suất", Size = new Size(96, 36) };
        private readonly System.Windows.Forms.Timer statusTimer = new() { Interval = 1000 };
        private readonly ToolTip tip = new();
        private readonly List<(RectangleF Box, ManagerShowtimeRow Row)> blocks = new();
        private static readonly string?[] StatusFilterCodes =
        {
            null, ManagerShowtimeStatus.Scheduled, ManagerShowtimeStatus.OnSale,
            ManagerShowtimeStatus.SalesClosed, ManagerShowtimeStatus.SalesEnded, ManagerShowtimeStatus.Cancelled
        };

        private readonly ComboBox cboRoomFilter = ManagerUi.FilterBox(150, "Tất cả phòng");
        private readonly ComboBox cboStatusFilter = ManagerUi.FilterBox(150,
            "Tất cả trạng thái", "Chưa mở bán", "Đang bán", "Dừng bán", "Hết giờ bán", "Đã hủy");
        private ManagerShowtimeRow[] rows = Array.Empty<ManagerShowtimeRow>();
        private ManagerShowtimeRow[] visibleRows = Array.Empty<ManagerShowtimeRow>();
        private DateTimeOffset renderedAt;
        private bool refreshingFilter;

        public UcScheduleCoordinator()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal UcScheduleCoordinator(InternalManagerApiClient api) : this()
        {
            this.api = api;
            UpdateActions();
            Load += async (_, _) => await LoadAsync();
            statusTimer.Tick += (_, _) =>
            {
                if (Visible)
                    RefreshStatuses(DateTimeOffset.UtcNow);
            };
            statusTimer.Start();
        }

        private void SetupRuntime()
        {
            UiTheme.StyleGrid(gridPrice);
            gridPrice.AllowUserToAddRows = false;
            gridPrice.MultiSelect = false;
            gridPrice.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridPrice.Columns.Insert(colEdit.Index, colSold);
            gridPrice.Columns.Insert(colEdit.Index, colStatus);
            colEdit.Text = "Sửa giá";
            colEdit.UseColumnTextForButtonValue = true;

            lblDate.Text = "Ngày chiếu:";
            dtpDate.Value = DateTime.Today;
            dtpDate.ValueChanged += async (_, _) => await LoadAsync();

            int x = btnAdd.Right + 12;
            foreach (var button in new[] { btnOpenSale, btnCloseSale, btnCancel })
            {
                button.Location = new Point(x, btnAdd.Top);
                x += button.Width + 8;
                toolbar.Controls.Add(button);
            }

            // Bộ lọc phòng / trạng thái, áp dụng cho cả bảng giá và timeline.
            cboStatusFilter.Anchor = cboRoomFilter.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            cboStatusFilter.Location = new Point(toolbar.Width - cboStatusFilter.Width, 8);
            cboRoomFilter.Location = new Point(cboStatusFilter.Left - cboRoomFilter.Width - 8, 8);
            toolbar.Controls.Add(cboRoomFilter);
            toolbar.Controls.Add(cboStatusFilter);
            cboRoomFilter.SelectedIndexChanged += (_, _) =>
            {
                if (!refreshingFilter)
                    RenderRows(Selected?.Id);
            };
            cboStatusFilter.SelectedIndexChanged += (_, _) => RenderRows(Selected?.Id);

            btnOpenSale.Click += async (_, _) => await ChangeStatusAsync(ManagerShowtimeStatus.OnSale);
            btnCloseSale.Click += async (_, _) => await ChangeStatusAsync(ManagerShowtimeStatus.SalesClosed);
            btnCancel.Click += async (_, _) => await ChangeStatusAsync(ManagerShowtimeStatus.Cancelled);
            gridPrice.CurrentCellChanged += (_, _) =>
            {
                UpdateActions();
                tl.Invalidate();
            };
            tabs.SelectedIndexChanged += (_, _) =>
            {
                if (tabs.SelectedTab == tabPrice && Selected is { } row)
                    SelectShowtime(row.Id);
            };

            btnAdd.Click += async (_, __) =>
            {
                if (api is null)
                    return;
                using var modal = new AddShowtimeModal(api, DateOnly.FromDateTime(dtpDate.Value));
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    int? createdId = modal.CreatedShowtime?.Id;
                    if (modal.CreatedShowtime is { } created && created.StartsAt.Date != dtpDate.Value.Date)
                        dtpDate.Value = created.StartsAt.Date; // ValueChanged tự tải lại
                    else
                        await LoadAsync(createdId);
                }
            };
            gridPrice.CellContentClick += async (_, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == colEdit.Index &&
                    gridPrice.Rows[e.RowIndex].Tag is ManagerShowtimeRow row)
                    await EditPriceAsync(row);
            };

            // Timeline vẽ bằng GDI+ theo từng phòng; ẩn các khối mẫu của bản thiết kế.
            foreach (Control control in tl.Controls)
                control.Visible = false;
            ManagerUi.EnableDoubleBuffer(tl);
            tl.Paint += PaintTimeline;
            tl.Resize += (_, _) => tl.Invalidate();
            tl.Scroll += (_, _) => tl.Invalidate();
            tl.MouseWheel += (_, _) => tl.Invalidate();
            tl.MouseMove += (_, e) =>
            {
                var hit = blocks.FirstOrDefault(block => block.Box.Contains(e.Location));
                string text = hit.Row is null ? string.Empty
                    : $"{hit.Row.Movie} · {hit.Row.Format}\n{hit.Row.StartsAt:HH:mm}–{hit.Row.EndsAt:HH:mm} (dọn phòng đến {hit.Row.BusyUntil:HH:mm})\n" +
                      $"{ManagerShowtimeStatus.Display(hit.Row.StatusAt(renderedAt))} · {hit.Row.SoldTickets}/{hit.Row.TotalSeats} vé\nNhấp để chọn · nhấp đúp để sửa giá";
                if (tip.GetToolTip(tl) != text)
                    tip.SetToolTip(tl, text);
            };
            tl.MouseClick += (_, e) =>
            {
                var hit = blocks.FirstOrDefault(block => block.Box.Contains(e.Location));
                if (hit.Row is not null)
                    SelectShowtime(hit.Row.Id);
            };
            tl.MouseDoubleClick += async (_, e) =>
            {
                var hit = blocks.FirstOrDefault(block => block.Box.Contains(e.Location));
                if (hit.Row is not null)
                    await EditPriceAsync(hit.Row);
            };

            Disposed += DisposeRuntime;
            UpdateActions();
        }

        private void DisposeRuntime(object? sender, EventArgs e)
        {
            Disposed -= DisposeRuntime;
            statusTimer.Dispose();
            tip.Dispose();
            lifetime.Cancel();
            lifetime.Dispose();
        }

        private ManagerShowtimeRow? Selected => gridPrice.CurrentRow?.Tag as ManagerShowtimeRow;

        /// <summary>Chọn suất ở cả hai tab: dòng tương ứng ở Bảng giá được chọn, khối trên timeline được viền đậm.</summary>
        private void SelectShowtime(int showtimeId)
        {
            foreach (DataGridViewRow row in gridPrice.Rows)
            {
                if (row.Tag is not ManagerShowtimeRow showtime || showtime.Id != showtimeId)
                    continue;
                gridPrice.CurrentCell = row.Cells[0];
                if (gridPrice.Visible && !row.Displayed)
                    gridPrice.FirstDisplayedScrollingRowIndex = row.Index;
                break;
            }
            UpdateActions();
            tl.Invalidate();
        }

        private async Task LoadAsync(int? select = null)
        {
            if (api is null)
                return;
            select ??= Selected?.Id;
            await ManagerUi.RunAsync(this, async () =>
            {
                rows = await api.GetShowtimesAsync(DateOnly.FromDateTime(dtpDate.Value), lifetime.Token);
                RefreshRoomFilter();
                RenderRows(select);
            }, "Chưa tải được lịch chiếu.");
            UpdateActions();
        }

        /// <summary>Cập nhật danh sách phòng trong bộ lọc theo ngày đang xem, giữ phòng đang chọn nếu còn.</summary>
        private void RefreshRoomFilter()
        {
            string? current = cboRoomFilter.SelectedIndex > 0 ? cboRoomFilter.SelectedItem?.ToString() : null;
            refreshingFilter = true;
            try
            {
                cboRoomFilter.BeginUpdate();
                cboRoomFilter.Items.Clear();
                cboRoomFilter.Items.Add("Tất cả phòng");
                cboRoomFilter.Items.AddRange(rows.Select(row => row.Auditorium).Distinct().OrderBy(name => name)
                    .Cast<object>().ToArray());
                cboRoomFilter.SelectedItem = current is not null && cboRoomFilter.Items.Contains(current) ? current : "Tất cả phòng";
            }
            finally
            {
                cboRoomFilter.EndUpdate();
                refreshingFilter = false;
            }
        }

        private bool MatchesFilter(ManagerShowtimeRow row)
        {
            string? room = cboRoomFilter.SelectedIndex > 0 ? cboRoomFilter.SelectedItem?.ToString() : null;
            string? status = StatusFilterCodes[Math.Max(0, cboStatusFilter.SelectedIndex)];
            return (room is null || row.Auditorium == room) && (status is null || row.StatusAt(renderedAt) == status);
        }

        private void RefreshStatuses(DateTimeOffset now)
        {
            if (rows.Any(row => row.StatusAt(renderedAt) != row.StatusAt(now)))
                RenderRows(Selected?.Id, now);
            else
                UpdateActions();
        }

        private void RenderRows(int? select, DateTimeOffset? now = null)
        {
            renderedAt = now ?? DateTimeOffset.UtcNow;
            visibleRows = rows.Where(MatchesFilter).ToArray();
            gridPrice.Rows.Clear();
            foreach (var row in visibleRows)
            {
                int index = gridPrice.Rows.Add(row.Code, row.Auditorium, $"{row.Movie} ({row.Format})",
                    $"{row.StartsAt:HH:mm}–{row.EndsAt:HH:mm}", ManagerUi.Money(row.Standard), ManagerUi.Money(row.Vip),
                    ManagerUi.Money(row.Sweetbox), ManagerUi.Money(row.Surcharge),
                    $"{row.SoldTickets}/{row.TotalSeats}", ManagerShowtimeStatus.Display(row.StatusAt(renderedAt)));
                var gridRow = gridPrice.Rows[index];
                gridRow.Tag = row;
                if (row.SalesStatus == ManagerShowtimeStatus.Cancelled)
                    gridRow.DefaultCellStyle.ForeColor = UiTheme.TextMuted;
                if (row.Id == select)
                    gridPrice.CurrentCell = gridRow.Cells[0];
            }

            string count = visibleRows.Length == rows.Length ? $"{rows.Length} suất" : $"{visibleRows.Length}/{rows.Length} suất";
            lblSubtitle.Text = $"{count} ngày {dtpDate.Value:dd/MM/yyyy} · giá hiển thị là giá POS đang thu (đã gồm phụ thu)";
            int roomCount = visibleRows.Select(row => row.Auditorium).Distinct().Count();
            tl.AutoScrollMinSize = new Size(0, TimelineHeaderHeight + Math.Max(1, roomCount) * TimelineRowHeight + 1);
            tip.SetToolTip(tl, string.Empty);
            tl.Invalidate();
            UpdateActions();
        }

        private void UpdateActions()
        {
            var row = Selected;
            var now = DateTimeOffset.UtcNow;
            bool upcoming = api is not null && row is not null && row.StartsAt > now;
            bool pastCutoff = row is not null && row.SalesEndAt <= now;
            btnOpenSale.Enabled = upcoming && !pastCutoff && row!.SalesStatus is ManagerShowtimeStatus.Scheduled or ManagerShowtimeStatus.SalesClosed;
            btnCloseSale.Enabled = upcoming && row!.StatusAt(now) == ManagerShowtimeStatus.OnSale;
            // Suất đang chiếu gặp sự cố vẫn hủy được; chiếu xong thì không.
            bool ended = row is not null && row.EndsAt <= now;
            btnCancel.Enabled = api is not null && row is not null && !ended && row.SalesStatus != ManagerShowtimeStatus.Cancelled;
            btnAdd.Enabled = api is not null;
            lblSelectedShowtime.Text = row is null ? string.Empty
                : $"{row.Movie} · {row.Code} · {row.Auditorium} · {row.StartsAt:HH:mm}–{row.EndsAt:HH:mm}" +
                  (ended && row.SalesStatus != ManagerShowtimeStatus.Cancelled ? " · đã chiếu xong, không hủy được"
                      : pastCutoff && row.SalesStatus != ManagerShowtimeStatus.Cancelled ? $" · đã hết giờ bán từ {row.SalesEndAt:HH:mm}" : string.Empty);
        }

        private async Task ChangeStatusAsync(string status)
        {
            if (api is null || Selected is not { } row)
                return;
            // Thao tác từ timeline: chuyển sang Bảng giá & phụ thu, đúng dòng suất đang chọn rồi mới hỏi xác nhận.
            if (tabs.SelectedTab == tabTl)
            {
                tabs.SelectedTab = tabPrice;
                SelectShowtime(row.Id);
            }
            string target = $"{row.Code} – {row.Movie} ({row.Auditorium}, {row.StartsAt:HH:mm dd/MM})";
            string question = status switch
            {
                ManagerShowtimeStatus.OnSale => $"Mở bán suất {target}?",
                ManagerShowtimeStatus.SalesClosed => $"Dừng bán suất {target}? Vé đã bán vẫn giữ nguyên.",
                _ => $"Hủy suất {target}? Hệ thống sẽ ngừng soát vé và đưa các đơn đã thanh toán vào hàng duyệt hoàn toàn bộ."
            };
            if (status == ManagerShowtimeStatus.Cancelled && row.SoldTickets > 0)
            {
                bool canReview = true;
                if (!await ManagerUi.RunAsync(this, async () => canReview = await api.HasOtherRefundReviewerAsync(lifetime.Token)))
                    return;
                if (!canReview)
                    question += "\n\n⚠ " + ManagerUi.NoRefundReviewer;
            }
            if (MessageBox.Show(FindForm(), question, "Trạng thái suất chiếu", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            string? reason = null;
            if (status == ManagerShowtimeStatus.Cancelled)
            {
                using var dialog = new CancelShowtimeDialog(target);
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                    return;
                reason = dialog.Reason;
            }
            if (await ManagerUi.RunAsync(this, () => api.UpdateShowtimeStatusAsync(row.Id, status, lifetime.Token, reason)))
                await LoadAsync(row.Id);
        }

        private async Task EditPriceAsync(ManagerShowtimeRow row)
        {
            if (api is null)
                return;
            using var modal = new EditShowtimePriceModal(api, row);
            if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync(row.Id);
        }

        /// <summary>Timeline theo phòng: phần đặc là thời lượng phim, phần gạch chéo là 20 phút dọn phòng.</summary>
        private void PaintTimeline(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int selectedId = Selected?.Id ?? 0;
            using var titleFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            using var oneLine = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };
            blocks.Clear();
            using var font = new Font("Segoe UI", 8.5F);
            using var bold = new Font("Segoe UI", 9F, FontStyle.Bold);
            using var muted = new SolidBrush(UiTheme.TextMuted);
            using var text = new SolidBrush(UiTheme.TextMain);
            using var gridPen = new Pen(UiTheme.Border);

            var roomNames = visibleRows.Select(row => row.Auditorium).Distinct().ToList();
            var day = DateOnly.FromDateTime(dtpDate.Value).ToDateTime(TimeOnly.MinValue);
            int firstHour = DefaultFirstHour, lastHour = DefaultLastHour;
            foreach (var row in visibleRows)
            {
                firstHour = Math.Min(firstHour, (int)Math.Floor((row.StartsAt.DateTime - day).TotalHours));
                lastHour = Math.Max(lastHour, (int)Math.Ceiling((row.BusyUntil.DateTime - day).TotalHours));
            }
            const int labelWidth = 154, rowHeight = TimelineRowHeight;
            int scrollY = tl.AutoScrollPosition.Y;
            int headerBottom = TimelineHeaderHeight + scrollY;
            int left = labelWidth, right = tl.ClientSize.Width - 16;
            if (right <= left)
                return;
            float hourWidth = (float)(right - left) / (lastHour - firstHour);

            for (int hour = firstHour; hour <= lastHour; hour++)
            {
                float hx = left + (hour - firstHour) * hourWidth;
                g.DrawLine(gridPen, hx, headerBottom - 6, hx, headerBottom + Math.Max(1, roomNames.Count) * rowHeight);
                g.DrawString($"{hour % 24:00}h", font, muted, hx - 10, 6 + scrollY);
            }

            if (roomNames.Count == 0)
            {
                string empty = api is null ? "Chưa kết nối máy chủ."
                    : rows.Length > 0 ? "Không có suất nào khớp bộ lọc."
                    : "Chưa có suất nào trong ngày. Bấm \"+ Xếp Suất Mới\".";
                g.DrawString(empty,
                    font, muted, left + 8, headerBottom + 16);
                return;
            }

            for (int i = 0; i < roomNames.Count; i++)
            {
                float top = headerBottom + i * rowHeight;
                g.DrawLine(gridPen, 0, top + rowHeight, right, top + rowHeight);
                g.DrawString(roomNames[i], bold, text, new RectangleF(6, top + 20, labelWidth - 10, 24), oneLine);

                foreach (var row in visibleRows.Where(item => item.Auditorium == roomNames[i]))
                {
                    double start = (row.StartsAt.DateTime - day).TotalHours;
                    double busy = (row.BusyUntil.DateTime - day).TotalHours;
                    double end = (row.EndsAt.DateTime - day).TotalHours;
                    float x1 = left + (float)((Math.Max(start, firstHour) - firstHour) * hourWidth);
                    float x2 = left + (float)((Math.Min(busy, lastHour) - firstHour) * hourWidth);
                    float xEnd = left + (float)((Math.Min(end, lastHour) - firstHour) * hourWidth);
                    if (x2 <= x1)
                        continue;

                    var box = new RectangleF(x1, top + 8, x2 - x1, rowHeight - 16);
                    var color = row.StatusAt(renderedAt) switch
                    {
                        ManagerShowtimeStatus.OnSale => UiTheme.Primary,
                        ManagerShowtimeStatus.Scheduled => UiTheme.Amber,
                        ManagerShowtimeStatus.SalesClosed or ManagerShowtimeStatus.SalesEnded => UiTheme.TextMuted,
                        _ => UiTheme.Border
                    };
                    using (var fill = new SolidBrush(color))
                        g.FillRectangle(fill, box.X, box.Y, Math.Max(2, xEnd - x1), box.Height);
                    if (x2 > xEnd)
                    {
                        using var cleanup = new HatchBrush(HatchStyle.BackwardDiagonal, color, UiTheme.CardBg);
                        g.FillRectangle(cleanup, xEnd, box.Y, x2 - xEnd, box.Height);
                    }

                    Brush foreground = row.SalesStatus == ManagerShowtimeStatus.Cancelled ? text : Brushes.White;
                    float textWidth = Math.Max(10, xEnd - x1 - 8);
                    g.DrawString(row.Movie, titleFont, foreground, new RectangleF(box.X + 5, box.Y + 4, textWidth, 18), oneLine);
                    g.DrawString($"{row.StartsAt:HH:mm}–{row.EndsAt:HH:mm}", font, foreground,
                        new RectangleF(box.X + 5, box.Y + 24, textWidth, 18), oneLine);
                    if (row.Id == selectedId)
                    {
                        using var outline = new Pen(UiTheme.TextMain, 3);
                        g.DrawRectangle(outline, box.X + 1, box.Y + 1, box.Width - 2, box.Height - 2);
                    }
                    blocks.Add((box, row));
                }
            }
        }
    }
}
