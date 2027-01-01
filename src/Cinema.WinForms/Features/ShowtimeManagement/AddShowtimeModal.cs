using System;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShowtimeManagement
{
    /// <summary>
    /// Xếp suất mới. Giờ kết thúc = giờ bắt đầu + thời lượng phim; phòng bận thêm 20 phút dọn dẹp.
    /// Máy chủ kiểm tra chống trùng lịch trong cùng phòng và tự sinh ghế theo suất.
    /// </summary>
    public partial class AddShowtimeModal : Form
    {
        private sealed record MovieItem(ManagerMovieOption Movie)
        {
            public override string ToString() =>
                $"{Movie.Title} ({Movie.DurationMinutes} phút · {ManagerMovieStatus.Display(Movie.ReleaseStatus)})";
        }

        private sealed record RoomItem(ManagerRoomOption Room, string Format)
        {
            public override string ToString() => $"{Room.Name} - {Format}";
        }

        private readonly InternalManagerApiClient? api;
        private readonly CancellationTokenSource lifetime = new();
        private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private int cleanupMinutes = 20;
        private OperatingHours? hours;
        private bool optionsReady;
        private ManagerShowtimeRow[] nearbyShowtimes = Array.Empty<ManagerShowtimeRow>();
        private DateOnly? loadedDay;

        public AddShowtimeModal()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal AddShowtimeModal(InternalManagerApiClient api, DateOnly date) : this()
        {
            this.api = api;
            var day = date.ToDateTime(TimeOnly.MinValue);
            dtpDate.Value = day < DateTime.Today ? DateTime.Today : day;
            Load += async (_, _) => await LoadOptionsAsync();
        }

        internal ManagerShowtimeRow? CreatedShowtime { get; private set; }

        private void SetupRuntime()
        {
            dtpDate.Value = DateTime.Today;
            dtpDate.MinDate = DateTime.Today;
            dtpStartTime.Value = DateTime.Today.AddHours(14);
            txtEndTime.Text = string.Empty;
            btnSave.Enabled = false;

            cboMovie.SelectedIndexChanged += (_, _) => UpdateEndTime();
            cboRoom.SelectedIndexChanged += (_, _) => UpdateEndTime();
            dtpDate.ValueChanged += async (_, _) =>
            {
                UpdateEndTime();
                await LoadNearbyShowtimesAsync();
            };
            dtpStartTime.ValueChanged += (_, _) => UpdateEndTime();
            cboMovie.Validating += (_, _) => errors.SetError(cboMovie, cboMovie.SelectedItem is null ? "Chọn phim." : string.Empty);
            cboRoom.Validating += (_, _) => errors.SetError(cboRoom, cboRoom.SelectedItem is null ? "Chọn phòng và định dạng." : string.Empty);

            btnCancel.CausesValidation = false;
            btnCancel.Click += (_, __) => { DialogResult = DialogResult.Cancel; Close(); };
            btnSave.Click += async (_, __) => await SaveAsync();
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); errors.Dispose(); };
        }

        private async Task LoadOptionsAsync()
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                var options = await api.GetShowtimeOptionsAsync(lifetime.Token);
                cleanupMinutes = options.CleanupMinutes;
                hours = new OperatingHours(options.OpensAt, options.ClosesAt);
                cboMovie.Items.Clear();
                foreach (var movie in options.Movies)
                    cboMovie.Items.Add(new MovieItem(movie));
                cboRoom.Items.Clear();
                foreach (var room in options.Rooms)
                {
                    cboRoom.Items.Add(new RoomItem(room, "2D"));
                    if (room.Supports3D)
                        cboRoom.Items.Add(new RoomItem(room, "3D"));
                }

                if (cboMovie.Items.Count > 0)
                    cboMovie.SelectedIndex = 0;
                if (cboRoom.Items.Count > 0)
                    cboRoom.SelectedIndex = 0;
                optionsReady = cboMovie.Items.Count > 0 && cboRoom.Items.Count > 0;
                btnSave.Enabled = optionsReady;
                if (cboMovie.Items.Count == 0)
                    lblNote.Text = "Chưa có phim nào được cấp phép chiếu. Hãy cấp phép ở mục Phim.";
                UpdateEndTime();
            }, "Chưa tải được danh sách phim và phòng.");
            await LoadNearbyShowtimesAsync();
        }

        /// <summary>Tải suất của ngày đang chọn và ngày trước đó (suất khuya kéo qua 0h) để báo trùng lịch ngay khi chọn giờ.</summary>
        private async Task LoadNearbyShowtimesAsync()
        {
            var day = DateOnly.FromDateTime(dtpDate.Value);
            if (api is null || loadedDay == day)
                return;
            try
            {
                var today = await api.GetShowtimesAsync(day, lifetime.Token);
                var previous = await api.GetShowtimesAsync(day.AddDays(-1), lifetime.Token);
                nearbyShowtimes = today.Concat(previous).ToArray();
                loadedDay = day;
            }
            catch (Exception ex) when (ex is HttpRequestException or PosPaymentApiException or System.Text.Json.JsonException
                                           or OperationCanceledException)
            {
                // Không tải được thì máy chủ vẫn kiểm tra trùng lịch khi lưu.
                nearbyShowtimes = Array.Empty<ManagerShowtimeRow>();
            }
            if (!IsDisposed)
                UpdateEndTime();
        }

        /// <summary>Lý do không thể xếp suất (giờ đã qua, ngoài giờ hoạt động, trước ngày khởi chiếu, trùng suất khác cùng phòng) hoặc null nếu hợp lệ.</summary>
        private string? ScheduleProblem(DateTime busy)
        {
            if (StartLocal <= DateTime.Now)
                return $"Giờ bắt đầu {StartLocal:HH:mm dd/MM} đã qua. Hãy chọn giờ ở tương lai.";
            if (hours is { } open && !open.CanStartAt(TimeOnly.FromDateTime(StartLocal)))
                return open.Problem(TimeOnly.FromDateTime(StartLocal));
            if (cboMovie.SelectedItem is MovieItem { Movie: var movie })
            {
                if (movie.ReleaseDate is not { } release)
                    return "Phim chưa có ngày khởi chiếu. Hãy nhập ngày khởi chiếu ở mục Phim trước.";
                if (DateOnly.FromDateTime(StartLocal) < release)
                    return $"Phim khởi chiếu ngày {release:dd/MM/yyyy}. Hãy chọn từ ngày này trở đi.";
            }
            if (cboRoom.SelectedItem is not RoomItem room)
                return null;
            var conflict = nearbyShowtimes.FirstOrDefault(s =>
                s.AuditoriumId == room.Room.Id && s.SalesStatus != ManagerShowtimeStatus.Cancelled &&
                StartLocal < s.BusyUntil.LocalDateTime && s.StartsAt.LocalDateTime < busy);
            return conflict is null ? null
                : $"Trùng lịch với suất {conflict.Code} \"{conflict.Movie}\" ({conflict.StartsAt:HH:mm}–{conflict.BusyUntil:HH:mm}, " +
                  $"đã gồm dọn phòng) ở {room.Room.Name}. Hãy chọn giờ hoặc phòng khác.";
        }

        private DateTime StartLocal => dtpDate.Value.Date + dtpStartTime.Value.TimeOfDay;

        private void UpdateEndTime()
        {
            if (cboMovie.SelectedItem is not MovieItem item)
            {
                txtEndTime.Text = string.Empty;
                return;
            }

            var end = StartLocal.AddMinutes(item.Movie.DurationMinutes);
            var busy = end.AddMinutes(cleanupMinutes);
            txtEndTime.Text = $"{end:HH:mm dd/MM} · phòng trống lại lúc {busy:HH:mm}";
            if (ScheduleProblem(busy) is { } problem)
            {
                lblNote.Text = "⚠ " + problem;
                lblNote.ForeColor = UiTheme.Danger;
                btnSave.Enabled = false;
                return;
            }
            lblNote.ForeColor = UiTheme.TextMuted;
            btnSave.Enabled = optionsReady && api is not null;
            lblNote.Text = $"Phòng bị chiếm từ {StartLocal:HH:mm} đến {busy:HH:mm} (gồm {cleanupMinutes} phút dọn dẹp). " +
                           "Suất mới ở trạng thái Chưa mở bán: hãy đặt giá rồi bấm Mở bán.";
        }

        private async Task SaveAsync()
        {
            if (api is null || !ValidateChildren())
                return;
            if (cboMovie.SelectedItem is not MovieItem movie || cboRoom.SelectedItem is not RoomItem room)
                return;
            var busyUntil = StartLocal.AddMinutes(movie.Movie.DurationMinutes + cleanupMinutes);
            if (ScheduleProblem(busyUntil) is { } problem)
            {
                errors.SetError(dtpStartTime, problem);
                MessageBox.Show(this, problem, "Không thể xếp suất", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            errors.SetError(dtpStartTime, string.Empty);
            btnSave.Enabled = false;
            bool saved = await ManagerUi.RunAsync(this, async () =>
            {
                CreatedShowtime = await api.CreateShowtimeAsync(
                    new ManagerShowtimeInput(movie.Movie.Id, room.Room.Id, room.Format, StartLocal), lifetime.Token);
            });
            if (saved)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                btnSave.Enabled = true;
            }
        }
    }
}
