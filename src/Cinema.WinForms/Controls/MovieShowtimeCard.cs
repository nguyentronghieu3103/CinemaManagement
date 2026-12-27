using Cinema.WinForms.Features.TicketSales;

namespace Cinema.WinForms.Controls;

public partial class MovieShowtimeCard : UserControl
{
    private readonly Image? placeholderPoster;
    private Uri? posterUri;

    public MovieShowtimeCard()
    {
        InitializeComponent();
        placeholderPoster = picPoster.Image;
    }

    internal event EventHandler<ShowtimeSelectedEventArgs>? ShowtimeSelected;

    internal int RequiredHeight(int width)
    {
        if (flowShowtimes.Controls.Count == 0)
            return MinimumSize.Height;

        var button = flowShowtimes.Controls[0];
        int slotWidth = button.Width + button.Margin.Horizontal;
        int available = width - Padding.Horizontal - layoutCard.Padding.Horizontal -
            (int)layoutCard.ColumnStyles[0].Width - flowShowtimes.Padding.Horizontal;
        int perRow = Math.Max(1, available / slotWidth);
        int rows = (flowShowtimes.Controls.Count + perRow - 1) / perRow;
        int headerHeight = (int)(layoutMovie.RowStyles[0].Height + layoutMovie.RowStyles[1].Height);
        int height = Padding.Vertical + layoutCard.Padding.Vertical + headerHeight + flowShowtimes.Padding.Vertical +
            rows * (button.Height + button.Margin.Vertical);
        return Math.Max(MinimumSize.Height, height);
    }

    internal void SetMovie(ShowtimeMovie movie, IReadOnlyList<ShowtimeOption> showtimes, int? selectedId,
        MoviePosterCache posters)
    {
        lblMovieTitle.Text = movie.Title;
        lblDetails.Text = $"{movie.Genre}  •  {movie.DurationMinutes} phút";
        lblRating.Text = movie.Rating;
        lblRating.BackColor = movie.Rating is "C16" or "C18"
            ? Color.FromArgb(254, 243, 199)
            : Color.FromArgb(241, 245, 249);
        lblRating.ForeColor = movie.Rating is "C16" or "C18"
            ? Color.FromArgb(146, 64, 14)
            : Color.FromArgb(51, 65, 85);
        AccessibleName = movie.Title;
        picPoster.AccessibleName = $"Poster {movie.Title}";
        posterUri = movie.PosterUri;
        SetPoster(placeholderPoster);
        if (posterUri is { } uri)
            _ = LoadPosterAsync(uri, posters);

        while (flowShowtimes.Controls.Count > 0)
        {
            flowShowtimes.Controls[0].Dispose();
        }

        foreach (ShowtimeOption showtime in showtimes)
        {
            var button = new ShowtimeButton(movie.Title, showtime, DeviceDpi)
            {
                TabIndex = flowShowtimes.Controls.Count
            };
            button.Click += (_, _) =>
                ShowtimeSelected?.Invoke(this, new ShowtimeSelectedEventArgs(movie.Id, movie.Title, showtime, movie.PosterUri));
            flowShowtimes.Controls.Add(button);
        }

        HighlightShowtime(selectedId);
    }

    private async Task LoadPosterAsync(Uri uri, MoviePosterCache posters)
    {
        var image = await posters.LoadImageAsync(uri);
        if (image is null)
            return;

        if (IsDisposed || Disposing || posterUri != uri)
            image.Dispose();
        else
            SetPoster(image);
    }

    private void SetPoster(Image? image)
    {
        Image? previous = picPoster.Image;
        picPoster.Image = image;
        if (previous != placeholderPoster)
            previous?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            if (picPoster is not null)
                SetPoster(null);
            placeholderPoster?.Dispose();
        }

        base.Dispose(disposing);
    }

    internal void HighlightShowtime(int? selectedId)
    {
        foreach (ShowtimeButton button in flowShowtimes.Controls.OfType<ShowtimeButton>())
        {
            button.SetSelected(button.Showtime.Id == selectedId);
        }
    }

    private sealed class ShowtimeButton : Button
    {
        private readonly Font timeFont;

        internal ShowtimeButton(string movieTitle, ShowtimeOption showtime, int dpi)
        {
            Showtime = showtime;
            timeFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            AccessibleName = $"{movieTitle}, {showtime.StartsAt:HH:mm}, {showtime.Room}, {showtime.Format}, "
                + $"{showtime.SeatsRemaining}/{showtime.TotalSeats} ghế";
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            Enabled = showtime.SeatsRemaining > 0;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Size = new Size(Scale(102, dpi), Scale(68, dpi));
            Margin = new Padding(0, 0, Scale(8, dpi), Scale(6, dpi));
            FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 246, 255);
            FlatAppearance.MouseDownBackColor = Color.FromArgb(219, 234, 254);
        }

        internal ShowtimeOption Showtime { get; }

        internal void SetSelected(bool selected)
        {
            BackColor = selected ? Color.FromArgb(239, 246, 255) : Color.White;
            FlatAppearance.BorderColor = selected ? Color.FromArgb(37, 99, 235) : Color.FromArgb(226, 232, 240);
            AccessibleDescription = selected ? "Suất đang chọn" : string.Empty;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawLine(e.Graphics, $"{Showtime.StartsAt:HH:mm} · {Showtime.Format}", timeFont, Color.FromArgb(15, 23, 42), 5, 20);
            DrawLine(e.Graphics, Showtime.Room, Font, Color.FromArgb(51, 65, 85), 25, 18);
            DrawLine(e.Graphics, $"{Showtime.SeatsRemaining}/{Showtime.TotalSeats} ghế",
                Font, Color.FromArgb(71, 85, 105), 43, 18);
        }

        private void DrawLine(Graphics graphics, string text, Font font, Color color, int top, int height)
        {
            int inset = LogicalToDeviceUnits(4);
            var bounds = new Rectangle(inset, LogicalToDeviceUnits(top), Width - 2 * inset, LogicalToDeviceUnits(height));
            TextRenderer.DrawText(graphics, text, font, bounds, Enabled ? color : SystemColors.GrayText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timeFont.Dispose();
            }

            base.Dispose(disposing);
        }

        private static int Scale(int value, int dpi) => (int)Math.Round(value * dpi / 96.0);
    }
}
