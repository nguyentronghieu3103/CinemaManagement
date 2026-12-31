using System.Globalization;
using System.Text;
using Cinema.Shared;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.PosAi;

namespace Cinema.WinForms.Features.TicketSales;

public partial class ShowtimeSelectionView : UserControl
{
    private readonly List<MovieShowtimeCard> cards = [];
    private readonly MoviePosterCache posters = new();
    private readonly PosAiQuickOrderBar aiQuickOrderBar = new();
    private IReadOnlyList<ShowtimeMovie> movies = [];
    private string? loadMessage;
    private int columnCount;
    private int measuredGridWidth;
    private bool initialized;

    public ShowtimeSelectionView()
    {
        InitializeComponent();
        var counterSale = UiTheme.SecondaryButton("Chỉ bán bắp nước");
        counterSale.Font = UiTheme.H3;
        counterSale.Dock = DockStyle.Fill;
        counterSale.Margin = new Padding(0, 10, 0, 10);
        counterSale.Click += (_, _) => CounterSaleRequested?.Invoke();
        var heading = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2, RowCount = 1 };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(190)));
        heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        heading.Controls.Add(lblTitle, 0, 0);
        heading.Controls.Add(counterSale, 1, 0);
        layoutContent.Controls.Add(heading, 0, 1);

        var filterHost = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Color.Transparent };
        aiQuickOrderBar.QuickOrderSubmitted += prompt => AiQuickOrderRequested?.Invoke(prompt);
        aiQuickOrderBar.PreferredHeightChanged += (_, _) => UpdateResponsiveLayout();
        flowFilters.Dock = DockStyle.Fill;
        filterHost.Controls.Add(flowFilters);
        filterHost.Controls.Add(aiQuickOrderBar);
        layoutContent.Controls.Add(filterHost, 0, 2);

        gridMovies.ClientSizeChanged += (_, _) => ResizeCardRows();
    }

    public event EventHandler<ShowtimeSelectedEventArgs>? ShowtimeSelected;
    internal event EventHandler? DateChanged;
    /// <summary>Khách chỉ mua bắp nước: bỏ qua bước chọn suất và ghế.</summary>
    internal event Action? CounterSaleRequested;
    /// <summary>Nhân viên nhập yêu cầu bán vé nhanh bằng ngôn ngữ tự nhiên cho AI.</summary>
    internal event Action<string>? AiQuickOrderRequested;
    internal DateOnly SelectedDate => DateOnly.FromDateTime(dateShowtime.Value);

    internal void SetAiQuickOrderState(bool busy, string? statusMessage = null, bool isError = false) =>
        aiQuickOrderBar.SetState(busy, statusMessage, isError);

    private static DateTime Today => DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset).Date;

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ShowtimeSelectedEventArgs? SelectedShowtime { get; private set; }

    internal void SetMovies(IReadOnlyList<ShowtimeMovie> availableMovies)
    {
        movies = availableMovies;
        loadMessage = null;
        if (initialized)
        {
            UpdateFilterOptions();
        }
    }

    internal void ShowLoadMessage(string message)
    {
        movies = [];
        loadMessage = message;
        ApplyFilters();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (initialized || DesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
        {
            return;
        }

        dateShowtime.Value = Today;
        initialized = true;
        UpdateResponsiveLayout();
        UpdateFilterOptions();
    }

    private void UpdateFilterOptions()
    {
        ShowtimeOption[] showtimes = movies.SelectMany(movie => movie.Showtimes).ToArray();
        cboFormat.SelectedIndexChanged -= Filters_Changed;
        cboRoom.SelectedIndexChanged -= Filters_Changed;
        SetFilterOptions(cboFormat, showtimes.Select(showtime => showtime.Format));
        SetFilterOptions(cboRoom, showtimes.Select(showtime => showtime.Room));
        cboFormat.SelectedIndexChanged += Filters_Changed;
        cboRoom.SelectedIndexChanged += Filters_Changed;
        ApplyFilters();
    }

    private static void SetFilterOptions(ComboBox filter, IEnumerable<string> options)
    {
        object? selected = filter.SelectedItem;
        while (filter.Items.Count > 1)
        {
            filter.Items.RemoveAt(filter.Items.Count - 1);
        }

        filter.Items.AddRange(options.Distinct().Order().ToArray());
        filter.SelectedIndex = selected is null ? 0 : Math.Max(0, filter.Items.IndexOf(selected));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (initialized)
        {
            UpdateResponsiveLayout();
        }
    }

    private void BtnToday_Click(object? sender, EventArgs e) => SelectDate(Today);

    private void BtnTomorrow_Click(object? sender, EventArgs e) => SelectDate(Today.AddDays(1));

    private void SelectDate(DateTime date)
    {
        if (date == dateShowtime.Value.Date)
            DateChanged?.Invoke(this, EventArgs.Empty);
        else
            dateShowtime.Value = date;
    }

    private void Date_Changed(object? sender, EventArgs e)
    {
        if (initialized)
            DateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Filters_Changed(object? sender, EventArgs e)
    {
        if (initialized)
        {
            ApplyFilters();
        }
    }

    private void ApplyFilters()
    {
        DateTime selectedDate = dateShowtime.Value.Date;
        string search = NormalizeSearchText(txtSearch.Text.Trim());
        string? format = cboFormat.SelectedIndex > 0 ? (string?)cboFormat.SelectedItem : null;
        string? room = cboRoom.SelectedIndex > 0 ? (string?)cboRoom.SelectedItem : null;
        DateTime today = Today;
        SetQuickDateAppearance(btnToday, selectedDate == today);
        SetQuickDateAppearance(btnTomorrow, selectedDate == today.AddDays(1));

        var matches = new List<(ShowtimeMovie Movie, ShowtimeOption[] Showtimes)>();
        foreach (ShowtimeMovie movie in movies)
        {
            if (!NormalizeSearchText(movie.Title).Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            ShowtimeOption[] showtimes = movie.Showtimes.Where(showtime =>
                showtime.StartsAt.Date == selectedDate &&
                (format is null || showtime.Format == format) &&
                (room is null || showtime.Room == room)).ToArray();

            if (showtimes.Length > 0)
            {
                matches.Add((movie, showtimes));
            }
        }

        if (SelectedShowtime is { } selected &&
            !matches.Any(match => match.Showtimes.Any(showtime => showtime.Id == selected.Showtime.Id)))
        {
            SelectedShowtime = null;
        }

        gridMovies.SuspendLayout();
        try
        {
            while (gridMovies.Controls.Count > 0)
            {
                gridMovies.Controls[0].Dispose();
            }

            cards.Clear();
            foreach (var (movie, showtimes) in matches)
            {
                var card = new MovieShowtimeCard { Dock = DockStyle.Fill };
                card.SetMovie(movie, showtimes, SelectedShowtime?.Showtime.Id, posters);
                card.ShowtimeSelected += Card_ShowtimeSelected;
                cards.Add(card);
            }

            LayoutCards();
        }
        finally
        {
            gridMovies.ResumeLayout(true);
        }

        pnlMovieScroll.AutoScrollPosition = Point.Empty;
        gridMovies.Visible = cards.Count > 0;
        lblEmpty.Visible = cards.Count == 0;
        lblInstruction.Visible = cards.Count > 0;
        lblEmpty.Text = loadMessage ?? (movies.Count == 0 ? "Không có suất chiếu đang mở bán trong ngày này"
            : "Không tìm thấy suất chiếu phù hợp");
        UpdateSelectionLabel();
    }

    private void UpdateResponsiveLayout()
    {
        int filterWidth = flowFilters.Controls.Cast<Control>().Sum(control => control.Width + control.Margin.Horizontal)
            + flowFilters.Padding.Horizontal;
        int availableWidth = ClientSize.Width - layoutContent.Padding.Horizontal;
        int filterHeight = LogicalToDeviceUnits(availableWidth >= filterWidth ? 60 : 106);
        layoutContent.RowStyles[2].Height = aiQuickOrderBar.PreferredBarHeight + LogicalToDeviceUnits(6) + filterHeight;

        int nextColumnCount = availableWidth >= LogicalToDeviceUnits(1020) ? 2 : 1;
        if (columnCount != nextColumnCount)
        {
            columnCount = nextColumnCount;
            if (cards.Count > 0)
            {
                LayoutCards();
            }
        }
    }

    private void LayoutCards()
    {
        gridMovies.SuspendLayout();
        try
        {
            gridMovies.Controls.Clear();
            gridMovies.ColumnStyles.Clear();
            gridMovies.RowStyles.Clear();
            gridMovies.ColumnCount = columnCount;
            gridMovies.RowCount = (cards.Count + columnCount - 1) / columnCount;

            for (int column = 0; column < columnCount; column++)
            {
                gridMovies.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columnCount));
            }

            for (int row = 0; row < gridMovies.RowCount; row++)
            {
                gridMovies.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
            }

            int gap = LogicalToDeviceUnits(12);
            for (int index = 0; index < cards.Count; index++)
            {
                MovieShowtimeCard card = cards[index];
                int column = index % columnCount;
                card.Margin = new Padding(0, 0, column == columnCount - 1 ? 0 : gap, gap);
                card.TabIndex = index;
                gridMovies.Controls.Add(card, column, index / columnCount);
            }
        }
        finally
        {
            gridMovies.ResumeLayout(true);
        }

        ResizeCardRows(force: true);
    }

    private void ResizeCardRows(bool force = false)
    {
        int width = gridMovies.ClientSize.Width;
        if (columnCount == 0 || (!force && width == measuredGridWidth))
            return;

        measuredGridWidth = width;
        int columnWidth = width / columnCount;
        int totalHeight = 0;
        gridMovies.SuspendLayout();
        try
        {
            for (int row = 0; row < gridMovies.RowCount; row++)
            {
                int height = 0;
                for (int index = row * columnCount; index < Math.Min(cards.Count, (row + 1) * columnCount); index++)
                {
                    var card = cards[index];
                    height = Math.Max(height, card.RequiredHeight(columnWidth - card.Margin.Horizontal) + card.Margin.Vertical);
                }
                gridMovies.RowStyles[row].Height = height;
                totalHeight += height;
            }
            gridMovies.Height = totalHeight;
        }
        finally
        {
            gridMovies.ResumeLayout(true);
        }
    }

    private void Card_ShowtimeSelected(object? sender, ShowtimeSelectedEventArgs e)
    {
        SetSelection(e);
        ShowtimeSelected?.Invoke(this, e);
    }

    internal void ClearSelection() => SetSelection(null);

    private void SetSelection(ShowtimeSelectedEventArgs? selection)
    {
        SelectedShowtime = selection;
        foreach (MovieShowtimeCard card in cards)
        {
            card.HighlightShowtime(selection?.Showtime.Id);
        }

        UpdateSelectionLabel();
    }

    private void UpdateSelectionLabel()
    {
        lblSelected.Text = SelectedShowtime is { Showtime: var showtime }
            ? $"Đã chọn {showtime.StartsAt:HH:mm}  •  {showtime.Room}  •  {showtime.Format}"
            : string.Empty;
    }

    private static void SetQuickDateAppearance(Button button, bool selected)
    {
        button.BackColor = selected ? Color.FromArgb(239, 246, 255) : Color.White;
        button.ForeColor = selected ? Color.FromArgb(37, 99, 235) : Color.FromArgb(15, 23, 42);
        button.FlatAppearance.BorderColor = selected ? Color.FromArgb(37, 99, 235) : Color.FromArgb(226, 232, 240);
    }

    private static string NormalizeSearchText(string text)
    {
        string decomposed = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        return string.Concat(decomposed.Where(character =>
            char.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark));
    }
}

public sealed record ShowtimeOption(
    int Id,
    DateTime StartsAt,
    string Room,
    string Format,
    int SeatsRemaining,
    int TotalSeats);

public sealed class ShowtimeSelectedEventArgs(
    int movieId,
    string movieTitle,
    ShowtimeOption showtime,
    Uri? posterUri = null) : EventArgs
{
    public int MovieId { get; } = movieId;
    public string MovieTitle { get; } = movieTitle;
    public ShowtimeOption Showtime { get; } = showtime;
    public Uri? PosterUri { get; } = posterUri;
}

internal sealed record ShowtimeMovie(
    int Id,
    string Title,
    string Genre,
    int DurationMinutes,
    string Rating,
    IReadOnlyList<ShowtimeOption> Showtimes,
    Uri? PosterUri);
