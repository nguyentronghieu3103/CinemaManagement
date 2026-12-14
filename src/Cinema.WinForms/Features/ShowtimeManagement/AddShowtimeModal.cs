using System;
using System.Windows.Forms;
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
            dtpDate.ValueChanged += (_, _) => UpdateEndTime();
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
                btnSave.Enabled = cboMovie.Items.Count > 0 && cboRoom.Items.Count > 0;
                if (cboMovie.Items.Count == 0)
                    lblNote.Text = "Chưa có phim nào được Admin cấp phép chiếu.";
                UpdateEndTime();
            }, "Chưa tải được danh sách phim và phòng.");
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
            lblNote.Text = $"Phòng bị chiếm từ {StartLocal:HH:mm} đến {busy:HH:mm} (gồm {cleanupMinutes} phút dọn dẹp). " +
                           "Suất mới ở trạng thái Chưa mở bán: hãy đặt giá rồi bấm Mở bán.";
        }

        private async Task SaveAsync()
        {
            if (api is null || !ValidateChildren())
                return;
            if (cboMovie.SelectedItem is not MovieItem movie || cboRoom.SelectedItem is not RoomItem room)
                return;
            if (StartLocal <= DateTime.Now)
            {
                errors.SetError(dtpStartTime, "Giờ bắt đầu phải ở tương lai.");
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
