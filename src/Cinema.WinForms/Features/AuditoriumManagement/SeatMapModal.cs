using System;
using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.AuditoriumManagement
{
    /// <summary>
    /// Cấu hình sơ đồ ghế vật lý của một phòng. Công cụ:
    /// Thường / VIP đổi loại ghế đơn; Đôi bật lại ghế đôi; Khóa đánh dấu ghế hỏng (POS không bán).
    /// Ghế đôi chiếm 2 ô nên không đổi qua lại với ghế đơn.
    /// </summary>
    public partial class SeatMapModal : Form
    {
        private readonly InternalManagerApiClient? api;
        private readonly int auditoriumId;
        private readonly string roomName;
        private readonly CancellationTokenSource lifetime = new();
        private readonly Dictionary<int, (string Type, bool Active)> original = new();
        private readonly Dictionary<int, (string Type, bool Active)> current = new();
        private readonly Dictionary<int, Button> buttons = new();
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
                if (HasChanges && DialogResult != DialogResult.OK &&
                    MessageBox.Show(this, "Sơ đồ có thay đổi chưa lưu. Đóng và bỏ thay đổi?", "Sơ đồ ghế",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    e.Cancel = true;
            };
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        }

        private bool HasChanges => current.Any(item => original[item.Key] != item.Value);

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
            seatPanel.SuspendLayout();
            seatGrid.SuspendLayout();
            foreach (Control control in seatGrid.Controls.Cast<Control>().ToArray())
                control.Dispose();
            original.Clear();
            current.Clear();
            buttons.Clear();

            const int labelWidth = 28, gap = 6;
            int usable = seatPanel.ClientSize.Width - labelWidth - 24;
            int cell = Math.Clamp(usable / Math.Max(1, map.Columns), 30, 70);
            int seatHeight = 30;
            var rowLabels = new HashSet<int>();

            foreach (var seat in map.Seats)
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
                        Text = RowName(seat.Row)
                    });
                }

                var button = new Button
                {
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    Location = new Point(x, y),
                    Size = new Size(cell * seat.ColumnSpan - gap, seatHeight),
                    Text = seat.Code,
                    Tag = seat.SeatId,
                    TabStop = false
                };
                button.FlatAppearance.BorderSize = 0;
                button.Click += Seat_Click;
                original[seat.SeatId] = current[seat.SeatId] = (seat.SeatType, seat.IsActive);
                buttons[seat.SeatId] = button;
                ApplySeatStyle(button, current[seat.SeatId]);
                seatGrid.Controls.Add(button);
            }

            // Khung lưới vừa khít số hàng × số cột, rồi đặt vào giữa vùng sơ đồ.
            seatGrid.Size = new Size(labelWidth + 8 + map.Columns * cell, 8 + map.Rows * (seatHeight + gap) + 8);
            seatGrid.ResumeLayout();
            CenterSeatGrid();
            seatPanel.ResumeLayout();
            UpdateSaveState();
        }

        /// <summary>Căn lưới ghế vào giữa khung; nếu lưới lớn hơn khung thì sát trái/trên để cuộn được.</summary>
        private void CenterSeatGrid()
        {
            int x = Math.Max(0, (seatPanel.ClientSize.Width - seatGrid.Width) / 2);
            int y = Math.Max(0, (seatPanel.ClientSize.Height - seatGrid.Height) / 2);
            seatGrid.Location = new Point(x + seatPanel.AutoScrollPosition.X, y + seatPanel.AutoScrollPosition.Y);
        }

        private static string RowName(int row)
        {
            string name = string.Empty;
            while (row > 0)
            {
                row--;
                name = (char)('A' + row % 26) + name;
                row /= 26;
            }
            return name;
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
            if (sender is not Button { Tag: int seatId } button || !current.TryGetValue(seatId, out var state))
                return;

            bool sweetbox = state.Type == "Sweetbox";
            (string Type, bool Active) next = selectedTool switch
            {
                "locked" => (state.Type, !state.Active),
                "couple" when sweetbox => (state.Type, true),
                "vip" when !sweetbox => ("VIP", true),
                "normal" when !sweetbox => ("Standard", true),
                _ => state
            };
            if (next == state && selectedTool != "locked")
            {
                if (selectedTool == "couple" && !sweetbox || selectedTool != "couple" && sweetbox)
                    MessageBox.Show(this, "Ghế đôi chiếm 2 ô nên không đổi qua lại với ghế đơn. " +
                                          "Hãy dùng công cụ Khóa nếu ghế bị hỏng.", "Sơ đồ ghế",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            current[seatId] = next;
            ApplySeatStyle(button, next);
            UpdateSaveState();
        }

        private void UpdateSaveState()
        {
            int changed = current.Count(item => original[item.Key] != item.Value);
            btnSave.Enabled = api is not null && changed > 0;
            btnSave.Text = changed > 0 ? $"Lưu sơ đồ ({changed} ghế)" : "Lưu sơ đồ";
        }

        private async Task SaveAsync()
        {
            if (api is null || !HasChanges)
                return;
            var changes = current.Where(item => original[item.Key] != item.Value)
                .Select(item => new ManagerSeatChange(item.Key, item.Value.Type, item.Value.Active)).ToList();
            btnSave.Enabled = false;
            bool saved = await ManagerUi.RunAsync(this, async () =>
            {
                var map = await api.SaveSeatMapAsync(auditoriumId, new ManagerSeatMapInput(changes), lifetime.Token);
                BuildSeats(map);
            });
            if (saved)
            {
                MessageBox.Show(this, "Đã lưu sơ đồ ghế. Ghế khóa bị chặn bán ngay; loại ghế mới áp dụng cho các suất chưa bán ghế đó.",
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
