using System;
using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.AuditoriumManagement
{
    /// <summary>
    /// Cấu hình sơ đồ ghế vật lý của một phòng. Công cụ: Thường / VIP / Đôi đổi loại ghế; Khóa đánh dấu ghế hỏng (POS không bán).
    /// Ghế đôi gộp với ô bên phải. Chọn Thường hoặc VIP trên ghế đôi để tách thành hai ghế.
    /// </summary>
    public partial class SeatMapModal : Form
    {
        private readonly InternalManagerApiClient? api;
        private readonly int auditoriumId;
        private readonly string roomName;
        private readonly CancellationTokenSource lifetime = new();
        private ManagerSeatMap? original;
        private ManagerSeatLayout? layout;
        private readonly List<ManagerSeatEdit> edits = [];
        private bool saving;
        private readonly Panel seatGrid = new() { BackColor = Color.Transparent, Margin = Padding.Empty };
        private string selectedTool = "normal";

        public SeatMapModal() : this(string.Empty)
        {
        }

        public SeatMapModal(string roomName)
        {
            this.roomName = roomName;
            InitializeComponent();
            SetupRuntime();
        }

        internal SeatMapModal(InternalManagerApiClient api, int auditoriumId, string roomName) : this(roomName)
        {
            this.api = api;
            this.auditoriumId = auditoriumId;
            Load += async (_, _) => await LoadMapAsync();
        }

        private void SetupRuntime()
        {
            Text = "Sơ đồ ghế - " + roomName;
            seatPanel.AutoScroll = true;
            seatPanel.Controls.Add(seatGrid);
            seatPanel.Resize += (_, _) => CenterSeatGrid();
            ManagerUi.EnableDoubleBuffer(seatPanel);
            btnToolNormal.Click += (_, __) => SelectTool("normal");
            btnToolVip.Click += (_, __) => SelectTool("vip");
            btnToolCouple.Click += (_, __) => SelectTool("couple");
            btnToolLock.Click += (_, __) => SelectTool("locked");
            SelectTool("normal");
            btnSave.Enabled = false;
            btnSave.Click += async (_, __) => await SaveAsync();
            FormClosing += (_, e) =>
            {
                if (saving && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    return;
                }
                if (HasChanges && DialogResult != DialogResult.OK &&
                    MessageBox.Show(this, "Sơ đồ có thay đổi chưa lưu. Đóng và bỏ thay đổi?", "Sơ đồ ghế",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    e.Cancel = true;
            };
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        }

        private bool HasChanges => original is not null && layout is not null &&
            !original.Seats.Select(SeatState).OrderBy(seat => (seat.Row, seat.Column))
                .SequenceEqual(layout.Seats.Select(SeatState).OrderBy(seat => (seat.Row, seat.Column)));

        private static (int Row, int Column, string Type, bool Active) SeatState(ManagerSeat seat) =>
            (seat.Row, seat.Column, seat.SeatType, seat.IsActive);

        private async Task LoadMapAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                var map = await api.GetSeatMapAsync(auditoriumId, lifetime.Token);
                Text = $"Sơ đồ ghế - {map.Name} ({map.ScreenType}, {map.Rows} hàng × {map.Columns} cột)";
                BuildSeats(map);
            }, "Chưa tải được sơ đồ ghế.");
        }

        private void BuildSeats(ManagerSeatMap map)
        {
            lblScreen.Text = UiTheme.ScreenCaption(map.ScreenType);
            original = map;
            layout = new ManagerSeatLayout(map);
            edits.Clear();
            RenderSeats(map, layout);
        }

        private void RenderSeats(ManagerSeatMap map, ManagerSeatLayout currentLayout)
        {
            Point scroll = seatPanel.AutoScrollPosition;
            seatPanel.SuspendLayout();
            seatGrid.SuspendLayout();
            foreach (Control control in seatGrid.Controls.Cast<Control>().ToArray())
                control.Dispose();

            const int labelWidth = 28, gap = 6;
            int usable = seatPanel.ClientSize.Width - labelWidth - 24;
            int cell = Math.Clamp(usable / Math.Max(1, map.Columns), 30, 70);
            int seatHeight = 30;
            var rowLabels = new HashSet<int>();

            foreach (var seat in currentLayout.Seats.OrderBy(seat => seat.Row).ThenBy(seat => seat.Column))
            {
                int x = labelWidth + 8 + (seat.Column - 1) * cell;
                int y = 8 + (seat.Row - 1) * (seatHeight + gap);
                if (rowLabels.Add(seat.Row))
                {
                    seatGrid.Controls.Add(new Label
                    {
                        AutoSize = true,
                        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                        ForeColor = UiTheme.TextMain,
                        Location = new Point(4, y + 6),
                        Text = ManagerSeatLayout.RowName(seat.Row)
                    });
                }

                var button = new Button
                {
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    Location = new Point(x, y),
                    Size = new Size(cell * seat.ColumnSpan - gap, seatHeight),
                    Text = seat.Code,
                    Tag = seat,
                    TabStop = false
                };
                button.FlatAppearance.BorderSize = 0;
                button.Click += Seat_Click;
                ApplySeatStyle(button, (seat.SeatType, seat.IsActive));
                seatGrid.Controls.Add(button);
            }

            // Khung lưới vừa khít số hàng × số cột, rồi đặt vào giữa vùng sơ đồ.
            seatGrid.Size = new Size(labelWidth + 8 + map.Columns * cell, 8 + map.Rows * (seatHeight + gap) + 8);
            seatGrid.ResumeLayout();
            CenterSeatGrid();
            seatPanel.ResumeLayout();
            seatPanel.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
            UpdateSaveState();
        }

        /// <summary>Căn lưới ghế vào giữa khung; nếu lưới lớn hơn khung thì sát trái/trên để cuộn được.</summary>
        private void CenterSeatGrid()
        {
            int x = Math.Max(0, (seatPanel.ClientSize.Width - seatGrid.Width) / 2);
            int y = Math.Max(0, (seatPanel.ClientSize.Height - seatGrid.Height) / 2);
            seatGrid.Location = new Point(x + seatPanel.AutoScrollPosition.X, y + seatPanel.AutoScrollPosition.Y);
        }

        private static void ApplySeatStyle(Button button, (string Type, bool Active) state)
        {
            if (!state.Active)
            {
                button.BackColor = Color.FromArgb(17, 24, 39);
                button.ForeColor = Color.White;
                return;
            }

            switch (state.Type)
            {
                case "VIP":
                    button.BackColor = Color.FromArgb(217, 119, 6);
                    button.ForeColor = Color.White;
                    break;
                case "Sweetbox":
                    button.BackColor = Color.FromArgb(236, 72, 153);
                    button.ForeColor = Color.White;
                    break;
                default:
                    button.BackColor = Color.FromArgb(156, 163, 175);
                    button.ForeColor = Color.FromArgb(15, 23, 42);
                    break;
            }
        }

        private void Seat_Click(object? sender, EventArgs e)
        {
            if (saving || sender is not Button { Tag: ManagerSeat seat } || original is null || layout is null)
                return;

            (string Type, bool Active) next = selectedTool switch
            {
                "locked" => (seat.SeatType, !seat.IsActive),
                "couple" => ("Sweetbox", true),
                "vip" => ("VIP", true),
                _ => ("Standard", true)
            };
            if (next == (seat.SeatType, seat.IsActive))
                return;
            var edit = new ManagerSeatEdit(seat.Row, seat.Column, next.Type, next.Active);
            if (layout.Apply(edit) is { } reason)
            {
                MessageBox.Show(this, reason, "Sơ đồ ghế", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            edits.Add(edit);
            RenderSeats(original, layout);
            if (!HasChanges)
                edits.Clear();
        }

        private void UpdateSaveState()
        {
            btnSave.Enabled = api is not null && !saving && HasChanges;
        }

        private async Task SaveAsync()
        {
            if (api is null || original is null || saving || !HasChanges)
                return;
            var input = new ManagerSeatMapInput(null, edits.ToArray(), original.Seats);
            saving = true;
            UpdateSaveState();
            ManagerSeatLockImpact[] impact = [];
            bool canReview = true;
            if (!await ManagerUi.RunAsync(this, async () =>
                {
                    impact = await api.GetSeatLockImpactAsync(auditoriumId, input, lifetime.Token);
                    if (impact.Any(order => order.SkipReason is null))
                        canReview = await api.HasOtherRefundReviewerAsync(lifetime.Token);
                }))
            {
                saving = false;
                UpdateSaveState();
                return;
            }
            int refundCount = impact.Count(order => order.SkipReason is null);
            if (impact.Length > 0)
            {
                using var confirm = new SeatLockImpactModal(impact, canReview);
                if (confirm.ShowDialog(this) != DialogResult.OK)
                {
                    saving = false;
                    UpdateSaveState();
                    return;
                }
                input = input with
                {
                    RefundOrderIds = impact.Where(order => order.SkipReason is null).Select(order => order.OrderId).ToArray(),
                    LockReason = confirm.Reason
                };
            }
            bool saved = await ManagerUi.RunAsync(this, async () =>
            {
                var map = await api.SaveSeatMapAsync(auditoriumId, input, lifetime.Token);
                BuildSeats(map);
            });
            saving = false;
            if (saved)
            {
                MessageBox.Show(this, "Đã lưu sơ đồ ghế. Các suất sắp chiếu dùng sơ đồ mới khi mở lại màn chọn ghế." +
                    (refundCount > 0 ? $"\n\nĐã tạo khoản hoàn cho {refundCount} hóa đơn. " +
                        (canReview ? "Người khác (Quản lý hoặc Admin) cần duyệt các khoản này." : ManagerUi.NoRefundReviewer) : ""),
                    "Sơ đồ ghế", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
            else
            {
                UpdateSaveState();
            }
        }

        private void SelectTool(string tool)
        {
            selectedTool = tool;
            ResetToolButtons();
            Button active = tool switch
            {
                "vip" => btnToolVip,
                "couple" => btnToolCouple,
                "locked" => btnToolLock,
                _ => btnToolNormal
            };
            active.FlatAppearance.BorderSize = 2;
            active.FlatAppearance.BorderColor = Color.FromArgb(37, 99, 235);
        }

        private void ResetToolButtons()
        {
            foreach (var b in new[] { btnToolNormal, btnToolVip, btnToolCouple, btnToolLock })
            {
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.BorderColor = b.BackColor;
            }
        }
    }
}
