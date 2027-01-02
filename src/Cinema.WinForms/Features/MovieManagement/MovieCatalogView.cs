using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.MovieManagement;

/// <summary>
/// Danh mục phim: thêm/sửa thông tin gốc, bản quyền (nhà phát hành, hợp đồng, thời hạn, cho phép chiếu), ngừng chiếu sớm
/// hoặc chiếu lại, và xóa phim chưa có suất chiếu. Trạng thái chiếu tự tính theo ngày.
/// </summary>
internal sealed partial class MovieCatalogView : ManagerView
{
    private const int PageSize = 50;

    internal static readonly (string Code, string Label)[] LicenseStatuses =
    [
        (MovieLicenseStatus.Pending, "Chờ duyệt"),
        (MovieLicenseStatus.Approved, "Cho phép chiếu"),
        (MovieLicenseStatus.Suspended, "Tạm khóa"),
        (MovieLicenseStatus.Withdrawn, "Ngừng phát hành")
    ];

    private static readonly (string Label, string? Status, string? License)[] Filters =
    [
        ("Mọi phim", null, null),
        ("Đang chiếu", ManagerMovieStatus.NowShowing, null),
        ("Sắp chiếu", ManagerMovieStatus.ComingSoon, null),
        ("Ngừng chiếu", ManagerMovieStatus.Stopped, null),
        ("Chờ duyệt bản quyền", null, MovieLicenseStatus.Pending)
    ];

    private readonly InternalManagerApiClient api;

    private ManagerMovieDetail? current;
    private int page = 1;
    private int totalPages = 1;
    private int detailRequest;
    /// <summary>Nội dung form lúc vừa hiện, để biết có phần chưa lưu không.</summary>
    private string shownForm = "";
    private IReadOnlyList<string> availableGenres = [];
    private static readonly string[] DefaultGenres =
    [
        "Hành động", "Phiêu lưu", "Hài", "Tình cảm", "Tâm lý", "Kinh dị", "Hoạt hình",
        "Gia đình", "Giả tưởng", "Khoa học viễn tưởng", "Giật gân", "Hình sự", "Tài liệu"
    ];

    internal MovieCatalogView(InternalManagerApiClient api)
    {
        InitializeComponent();
        this.api = api;
        FormUi.DrawBorders(listCard, detailCard);
        posterUrl.MaxLength = trailerUrl.MaxLength = MovieMediaLinks.MaxLength;
        filter.Items.AddRange([.. Filters.Select(item => item.Label)]);
        ShowLicenseChoices(MovieLicenseStatus.Approved);
        FormUi.SelectFirst(filter, ageRating);

        // ---- Sự kiện ----
        FormUi.OnTypingPaused(search, async () => { page = 1; await ReloadListAsync(); });
        filter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadListAsync(); };
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadListAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadListAsync(); } };
        add.Click += (_, _) => StartCreate();
        grid.CellClick += async (_, e) => { if (e.RowIndex >= 0) await ShowSelectedAsync(); };
        grid.KeyUp += async (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) await ShowSelectedAsync(); };
        save.Click += async (_, _) => await SaveAsync();
        createMovie.Click += async (_, _) => await CreateAsync();
        toggleStopped.Click += async (_, _) => await ToggleStoppedAsync();
        deleteMovie.Click += async (_, _) => await DeleteAsync();
        title.TextChanged += (_, _) => FormUi.SetError(errTitle, null);
        genre.TextChanged += (_, _) => FormUi.SetError(errGenre, null);
        openGenres.Click += (_, _) => ShowGenrePicker();
        genre.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.F4 && !(e.Alt && e.KeyCode == Keys.Down)) return;
            e.SuppressKeyPress = true;
            ShowGenrePicker();
        };
        posterUrl.TextChanged += (_, _) => ValidateMediaLinks();
        trailerUrl.TextChanged += (_, _) => ValidateMediaLinks();
        releaseDate.ValueChanged += (_, _) =>
        {
            FormUi.SetError(errReleaseDate, null);
            FormUi.SetError(errLicenseDates, null);
        };
        licenseStart.ValueChanged += (_, _) => FormUi.SetError(errLicenseDates, null);
        licenseEnd.ValueChanged += (_, _) => FormUi.SetError(errLicenseDates, null);

        StartCreate();
    }

    private bool ValidateMediaLinks()
    {
        bool posterValid = MovieMediaLinks.IsPosterValid(posterUrl.Text, current?.PosterUrl);
        bool trailerValid = MovieMediaLinks.IsTrailerValid(trailerUrl.Text, current?.TrailerUrl);
        FormUi.SetError(errPosterUrl, posterValid ? null : MovieMediaLinks.PosterError);
        FormUi.SetError(errTrailerUrl, trailerValid ? null : MovieMediaLinks.TrailerError);
        return posterValid && trailerValid;
    }

    private void ShowGenrePicker()
    {
        var selected = ManagerMoviePage.SplitGenres(genre.Text).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var options = selected.Concat(availableGenres).Concat(DefaultGenres)
            .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        var list = new CheckedListBox
        {
            CheckOnClick = true, Font = genre.Font, BorderStyle = BorderStyle.None,
            AccessibleName = "Thể loại phim", Width = genreField.Width - 4
        };
        list.Height = list.ItemHeight * Math.Min(10, options.Length);
        foreach (var name in options)
            list.Items.Add(name, selected.Contains(name, StringComparer.OrdinalIgnoreCase));

        var popup = new ToolStripDropDown { Padding = new Padding(1) };
        popup.Items.Add(new ToolStripControlHost(list) { Margin = Padding.Empty, AutoSize = false, Size = list.Size });
        list.ItemCheck += (_, e) =>
        {
            string name = options[e.Index];
            if (e.NewValue == CheckState.Checked)
            {
                selected.Add(name);
                if (string.Join(", ", selected).Length > genre.MaxLength)
                {
                    selected.Remove(name);
                    e.NewValue = e.CurrentValue;
                    FormUi.SetError(errGenre, "Thể loại tối đa 80 ký tự.");
                    return;
                }
            }
            else
                selected.Remove(name);
            genre.Text = string.Join(", ", selected);
        };
        popup.Closed += (_, _) => popup.Dispose();
        popup.Show(genreField, new Point(0, genreField.Height));
        list.Focus();
    }

    protected override async Task LoadDataAsync()
    {
        await LoadDistributorsAsync();
        await ReloadAsync(selectFirst: true);
    }

    private async Task LoadDistributorsAsync()
    {
        ManagerDistributorRow[]? rows = null;
        if (await RunAsync(async () => rows = await api.GetDistributorsAsync(CancellationToken.None)) && rows is not null)
        {
            string text = distributor.Text;
            distributor.Items.Clear();
            distributor.Items.AddRange(rows.Select(r => (object)r.Name).ToArray());
            distributor.Text = text;
        }
    }

    /// <summary>
    /// Tìm, lọc hoặc đổi trang. Phim đang xem không còn trong danh sách thì chuyển sang phim đầu tiên,
    /// trừ khi có phần chưa lưu hoặc đang thêm phim mới.
    /// </summary>
    private async Task ReloadListAsync()
    {
        int? shown = current?.Id;
        await ReloadAsync(shown);
        if (shown is null || current?.Id != shown || FormState() != shownForm ||
            grid.Rows.Cast<DataGridViewRow>().Any(row => ((ManagerMovieRow)row.Tag!).Id == shown))
            return;
        if (grid.Rows.Count == 0)
        {
            StartCreate();
            search.Focus();
            return;
        }
        grid.CurrentCell = grid.Rows[0].Cells[0];
        grid.Rows[0].Selected = true;
        await ShowSelectedAsync();
    }

    private string FormState() => string.Join('\u001f', title.Text, genre.Text, duration.Value, ageRating.Text,
        FormUi.DateValue(releaseDate), posterUrl.Text, trailerUrl.Text, castText.Text, synopsis.Text, distributor.Text,
        contractNumber.Text, FormUi.DateValue(licenseStart), FormUi.DateValue(licenseEnd), licenseStatus.Text);

    private async Task ReloadAsync(int? selectId = null, bool selectFirst = false)
    {
        var (_, status, license) = Filters[Math.Max(0, filter.SelectedIndex)];
        ManagerMoviePage? result = null;
        if (!await RunAsync(async () => result = await api.GetMoviesAsync(status, license, null, search.Text.Trim(), page, PageSize, CancellationToken.None)) || result is null)
            return;

        availableGenres = result.Genres ?? [];
        totalPages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)PageSize));
        pageLabel.Text = $"Trang {page}/{totalPages} · {result.Total} phim";
        prev.Enabled = page > 1;
        next.Enabled = page < totalPages;

        grid.Rows.Clear();
        foreach (var m in result.Items)
        {
            int index = grid.Rows.Add(m.Title, m.Genre, m.DurationMinutes, m.AgeRating, m.DistributorName ?? "—",
                Period(m.LicenseStart, m.LicenseEnd), LicenseLabel(m.LicenseStatus), ManagerMovieStatus.Display(m.ReleaseStatus),
                $"{m.UpcomingShowtimes}/{m.Showtimes}");
            grid.Rows[index].Tag = m;
            grid.Rows[index].Cells[colRelease.Index].ToolTipText = ManagerMovieStatus.Display(m.ReleaseStatus);
            grid.Rows[index].Cells[colLicenseStatus.Index].Style.ForeColor = LicenseColor(m.LicenseStatus);
        }

        grid.ClearSelection();
        var target = selectId is { } id
            ? grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((ManagerMovieRow)r.Tag!).Id == id)
            : selectFirst && grid.Rows.Count > 0 ? grid.Rows[0] : null;
        if (target is not null)
        {
            grid.CurrentCell = target.Cells[0];
            target.Selected = true;
            await ShowSelectedAsync();
        }
    }

    private async Task ShowSelectedAsync()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not ManagerMovieRow row)
            return;
        if (current?.Id == row.Id)
            return;
        int request = ++detailRequest;
        ManagerMovieDetail? movie = null;
        if (!await RunAsync(async () => movie = await api.GetMovieAsync(row.Id, CancellationToken.None)) || movie is null)
            return;
        if (request == detailRequest)
            Fill(movie);
    }

    private void Fill(ManagerMovieDetail m)
    {
        current = m;
        detailTitle.Text = "CHI TIẾT PHIM & CẤP PHÉP";
        title.Text = m.Title;
        genre.Text = m.Genre;
        duration.Value = Math.Clamp(m.DurationMinutes, (int)duration.Minimum, (int)duration.Maximum);
        ageRating.SelectedItem = m.AgeRating;
        releaseDate.MinDate = m.ReleaseDate is { } release && release < Today
            ? release.ToDateTime(TimeOnly.MinValue) : Today.ToDateTime(TimeOnly.MinValue);
        FormUi.SetDate(releaseDate, m.ReleaseDate);
        posterUrl.Text = m.PosterUrl ?? "";
        trailerUrl.Text = m.TrailerUrl ?? "";
        castText.Text = m.CastText ?? "";
        synopsis.Text = m.Synopsis ?? "";

        distributor.Text = m.DistributorName ?? "";
        contractNumber.Text = m.ContractNumber ?? "";
        FormUi.SetDate(licenseStart, m.LicenseStart);
        FormUi.SetDate(licenseEnd, m.LicenseEnd);
        ShowLicenseChoices(m.LicenseStatus);
        ClearErrors();
        SetCreating(false);
        ShowState(m);
        shownForm = FormState();
    }

    /// <summary>Trạng thái chiếu và các nút phụ thuộc vào nó; không đụng tới phần đang nhập.</summary>
    private void ShowState(ManagerMovieDetail m)
    {
        current = m;
        string approved = m.ApprovedBy is null ? "Chưa có người duyệt."
            : $"Duyệt bởi {m.ApprovedBy}{(m.ApprovedAt is { } at ? " lúc " + FormUi.LocalTime(at) : "")}.";
        licenseInfo.Text = $"{approved}\nTrạng thái chiếu: {ManagerMovieStatus.Display(m.ReleaseStatus)} · {m.UpcomingShowtimes} suất sắp chiếu / {m.Showtimes} suất.";
        bool stopped = m.ReleaseStatus == ManagerMovieStatus.Stopped;
        toggleStopped.Text = stopped ? "Chiếu lại" : "Ngừng chiếu";
        // Phim hết hạn hoặc bị thu hồi cấp phép thì phải sửa bản quyền trước, không chiếu lại ngay được.
        toggleStopped.Visible = !stopped || m.StoppedByManager ||
            m.LicenseStatus == MovieLicenseStatus.Pending && !(m.LicenseEnd < Today);
        deleteMovie.Enabled = m.Showtimes == 0;
    }

    /// <summary>Tạm khóa và Ngừng phát hành không chọn mới được nữa, chỉ hiện ở phim cũ đang mang trạng thái đó.</summary>
    private void ShowLicenseChoices(string code)
    {
        licenseStatus.Items.Clear();
        licenseStatus.Items.AddRange([.. LicenseStatuses
            .Where(s => s.Code == code || MovieLicenseStatus.Selectable.Contains(s.Code)).Select(s => s.Label)]);
        licenseStatus.SelectedItem = LicenseLabel(code);
    }

    /// <summary>Thêm phim: nhập cả bản quyền rồi lưu một lần. Phim đã có cũng lưu cả hai phần bằng một nút.</summary>
    private void SetCreating(bool creating)
    {
        createMovie.Visible = creating;
        save.Visible = licenseInfo.Visible = toggleStopped.Visible = deleteMovie.Visible = !creating;
        SaveShortcut = creating ? createMovie : save;
    }

    private void StartCreate()
    {
        current = null;
        detailRequest++;
        grid.ClearSelection();
        detailTitle.Text = "THÊM PHIM MỚI";
        foreach (var box in new TextBox[] { title, genre, posterUrl, trailerUrl, castText, synopsis, contractNumber })
            box.Clear();
        duration.Value = 100;
        ageRating.SelectedIndex = 0;
        releaseDate.MinDate = Today.ToDateTime(TimeOnly.MinValue);
        FormUi.SetDate(releaseDate, null);
        distributor.Text = "";
        FormUi.SetDate(licenseStart, null);
        FormUi.SetDate(licenseEnd, null);
        ShowLicenseChoices(MovieLicenseStatus.Approved);
        ClearErrors();
        SetCreating(true);
        title.Focus();
    }

    private void ClearErrors()
    {
        FormUi.SetError(errTitle, null);
        FormUi.SetError(errGenre, null);
        FormUi.SetError(errReleaseDate, null);
        FormUi.SetError(errPosterUrl, null);
        FormUi.SetError(errTrailerUrl, null);
        FormUi.SetError(errLicenseDates, null);
    }

    private ManagerMovieInput? ReadInfo()
    {
        ClearErrors();
        bool valid = ValidateMediaLinks();
        if (string.IsNullOrWhiteSpace(title.Text))
        {
            FormUi.SetError(errTitle, "Vui lòng nhập tên phim.");
            valid = false;
        }
        if (string.IsNullOrWhiteSpace(genre.Text))
        {
            FormUi.SetError(errGenre, "Vui lòng nhập thể loại phim.");
            valid = false;
        }
        if (FormUi.DateValue(releaseDate) is { } release && release < Today && release != current?.ReleaseDate)
        {
            FormUi.SetError(errReleaseDate, "Ngày khởi chiếu không được trước hôm nay.");
            valid = false;
        }
        if (!valid)
            return null;
        return new ManagerMovieInput(title.Text.Trim(), genre.Text.Trim(), Blank(synopsis.Text), Blank(castText.Text),
            (short)duration.Value, ageRating.Text, Blank(posterUrl.Text), Blank(trailerUrl.Text), FormUi.DateValue(releaseDate));
    }

    private async Task CreateAsync()
    {
        var info = ReadInfo();
        var license = ReadLicense(FormUi.DateValue(releaseDate));
        if (info is null || license is null || !ConfirmNewDistributor(license.DistributorName))
            return;
        ManagerMovieDetail? saved = null;
        if (!await RunAsync(async () => saved = await api.CreateMovieAsync(new ManagerMovieSaveInput(info, license), CancellationToken.None)) || saved is null)
            return;
        FormUi.Info(FindForm(), $"Đã thêm phim \"{saved.Title}\" ({LicenseLabel(saved.LicenseStatus)})." + MissingReleaseWarning(saved));
        Fill(saved);
        await LoadDistributorsAsync();
        await ReloadAsync(saved.Id);
    }

    /// <summary>Lưu thông tin phim và bản quyền cùng một lần; ngày khởi chiếu được so với hạn bản quyền vừa nhập.</summary>
    private async Task SaveAsync()
    {
        if (current is not { } movie)
            return;
        var info = ReadInfo();
        var license = ReadLicense(FormUi.DateValue(releaseDate));
        if (info is null || license is null || !ConfirmNewDistributor(license.DistributorName))
            return;
        ManagerMovieDetail? saved = null;
        if (!await RunAsync(async () => saved = await api.UpdateMovieAsync(movie.Id, new ManagerMovieSaveInput(info, license), CancellationToken.None)) || saved is null)
            return;
        FormUi.Info(FindForm(), $"Đã lưu phim \"{saved.Title}\" ({LicenseLabel(saved.LicenseStatus)})." +
            (saved.StoppedByManager ? "\n\nPhim vẫn đang ngừng chiếu. Bấm \"Chiếu lại\" nếu muốn chiếu tiếp." : "") +
            MissingReleaseWarning(saved));
        Fill(saved);
        await LoadDistributorsAsync();
        await ReloadAsync(saved.Id);
    }

    private bool IsNewDistributor(string? name) =>
        name is not null && !string.Equals(name, current?.DistributorName, StringComparison.CurrentCultureIgnoreCase) &&
        !distributor.Items.Cast<string>().Any(item => string.Equals(item, name, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Lưu phim sẽ tự thêm nhà phát hành chưa có, nên hỏi lại phòng khi gõ sai tên.</summary>
    private bool ConfirmNewDistributor(string? name)
    {
        if (!IsNewDistributor(name) || FormUi.Confirm(FindForm(),
                $"Nhà phát hành \"{name}\" chưa có trong danh sách. Lưu phim sẽ thêm nhà phát hành mới này.\n\nBấm Không nếu gõ nhầm, rồi chọn lại trong danh sách."))
            return true;
        distributor.Focus();
        return false;
    }

    /// <summary>Phim chưa chốt ngày khởi chiếu vẫn lưu được, chỉ nhắc là chưa xếp suất được.</summary>
    private static string MissingReleaseWarning(ManagerMovieDetail saved) =>
        saved.LicenseStatus == MovieLicenseStatus.Approved && saved.ReleaseDate is null
            ? "\n\nLưu ý: phim chưa có ngày khởi chiếu nên chưa xếp được suất chiếu. Hãy nhập ngày khởi chiếu khi đã chốt lịch."
            : "";

    /// <summary>Đọc phần bản quyền; báo lỗi dưới ô ngày và trả null nếu chưa hợp lệ.</summary>
    private ManagerMovieLicenseInput? ReadLicense(DateOnly? release)
    {
        string status = LicenseStatuses.First(s => s.Label == licenseStatus.Text).Code;
        DateOnly? from = FormUi.DateValue(licenseStart), to = FormUi.DateValue(licenseEnd);
        var input = new ManagerMovieLicenseInput(Blank(distributor.Text), Blank(contractNumber.Text), from, to, status);
        // Không sửa bản quyền thì không bắt nhập lại, để phim hết hạn vẫn sửa được thông tin khác.
        bool unchanged = current is { } m && input == new ManagerMovieLicenseInput(m.DistributorName, m.ContractNumber,
            m.LicenseStart, m.LicenseEnd, m.LicenseStatus);
        string? problem = unchanged ? release != current!.ReleaseDate && release > to ? "Ngày khởi chiếu không được sau ngày hết hạn bản quyền." : null
            : from is { } a && to is { } b && b < a ? "Ngày hết hạn bản quyền phải sau ngày bắt đầu."
            : to is not null && from is null ? "Có ngày hết hạn thì phải có ngày bắt đầu bản quyền."
            : status == MovieLicenseStatus.Approved && (from is null || to is null) ? "Cho phép chiếu cần có ngày bắt đầu và ngày hết hạn bản quyền."
            : status == MovieLicenseStatus.Approved && to < Today ? "Ngày hết hạn bản quyền đã qua, không thể cho phép chiếu."
            : release > to ? "Ngày khởi chiếu không được sau ngày hết hạn bản quyền."
            : null;
        // Chỉ so khi một trong hai ngày vừa đổi; phim đã khởi chiếu từ trước thì vẫn ký lại bản quyền kỳ mới được.
        bool datesChanged = current is null || release != current.ReleaseDate || from != current.LicenseStart;
        if (problem is null && datesChanged && release >= Today && release < from)
            problem = "Ngày khởi chiếu không được trước ngày bắt đầu bản quyền.";
        FormUi.SetError(errLicenseDates, problem);
        return problem is null ? input : null;
    }

    /// <summary>Ngừng chiếu sớm hoặc chiếu lại. Còn suất sắp chiếu thì mở bảng hủy suất trước.</summary>
    private async Task ToggleStoppedAsync()
    {
        if (current is not { } movie)
            return;
        bool stop = movie.ReleaseStatus != ManagerMovieStatus.Stopped;
        if (stop && movie.UpcomingShowtimes > 0)
        {
            using (var modal = new UpcomingShowtimesModal(api, movie))
                modal.ShowDialog(FindForm());
            if (await RefreshStateAsync(movie.Id) is not { UpcomingShowtimes: 0 })
                return;
        }
        if (!FormUi.Confirm(FindForm(), stop ? $"Ngừng chiếu phim \"{movie.Title}\"? Phim sẽ không xếp được suất mới cho đến khi bấm \"Chiếu lại\"."
                : $"Cho phim \"{movie.Title}\" chiếu lại?"))
            return;
        if (await RunAsync(() => api.SetMovieStoppedAsync(movie.Id, stop, CancellationToken.None)))
            await RefreshStateAsync(movie.Id);
    }

    /// <summary>Tải lại trạng thái phim mà không làm mất phần đang nhập. Trả về null nếu chưa tải được hoặc đã chọn phim khác.</summary>
    private async Task<ManagerMovieDetail?> RefreshStateAsync(int id)
    {
        ManagerMovieDetail? movie = null;
        if (!await RunAsync(async () => movie = await api.GetMovieAsync(id, CancellationToken.None)) || movie is null || current?.Id != id)
            return null;
        ShowState(movie);
        await ReloadAsync(id);
        return movie;
    }

    private async Task DeleteAsync()
    {
        if (current is not { } movie)
            return;
        if (!FormUi.Confirm(FindForm(), $"Xóa hẳn phim \"{movie.Title}\" khỏi danh mục? Thao tác không hoàn tác được."))
            return;
        if (!await RunAsync(() => api.DeleteMovieAsync(movie.Id, CancellationToken.None)))
            return;
        StartCreate();
        await ReloadAsync();
    }

    internal static string LicenseLabel(string code) =>
        LicenseStatuses.FirstOrDefault(s => s.Code == code).Label ?? code;

    internal static System.Drawing.Color LicenseColor(string code) => code switch
    {
        MovieLicenseStatus.Approved => UiTheme.Success,
        MovieLicenseStatus.Pending => UiTheme.Amber,
        _ => UiTheme.Danger
    };

    internal static string Period(DateOnly? from, DateOnly? to) =>
        from is null && to is null ? "—" : $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
