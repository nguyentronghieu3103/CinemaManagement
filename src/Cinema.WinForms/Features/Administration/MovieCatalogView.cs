using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Danh mục phim cấp hệ thống: thêm/sửa thông tin gốc, cấp phép bản quyền (nhà phát hành, hợp đồng, thời hạn,
/// Cho phép chiếu / Tạm khóa / Ngừng phát hành) và xóa phim chưa có suất chiếu. Trạng thái chiếu tự tính theo ngày.
/// </summary>
internal sealed class MovieCatalogView : AdminView
{
    private const int PageSize = 50;

    internal static readonly (string Code, string Label)[] LicenseStatuses =
    [
        (AdminLicenseStatus.Pending, "Chờ duyệt"),
        (AdminLicenseStatus.Approved, "Cho phép chiếu"),
        (AdminLicenseStatus.Suspended, "Tạm khóa"),
        (AdminLicenseStatus.Withdrawn, "Ngừng phát hành")
    ];

    private readonly InternalAdminApiClient api;

    // Danh sách
    private readonly TextBox search = AdminUi.Text("Tìm tên phim, thể loại…", 100);
    private readonly ComboBox licenseFilter = ManagerUi.FilterBox(195, ["Mọi trạng thái cấp phép", .. LicenseStatuses.Select(s => s.Label)]);
    private readonly DataGridView grid = AdminUi.Grid(("title", "Tên phim", 150), ("genre", "Thể loại", 75),
        ("minutes", "Phút", 40), ("age", "Tuổi", 40), ("distributor", "Nhà phát hành", 100), ("license", "Bản quyền", 130),
        ("licenseStatus", "Cấp phép", 85), ("release", "Trạng thái chiếu", 115), ("showtimes", "Suất (sắp/tổng)", 65));
    private readonly Label pageLabel = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Margin = new Padding(8, 10, 8, 0) };
    private readonly Button prev = AdminUi.Sized(UiTheme.SecondaryButton("‹"), 40);
    private readonly Button next = AdminUi.Sized(UiTheme.SecondaryButton("›"), 40);

    // Chi tiết
    private readonly Label detailTitle = new() { Font = UiTheme.H3, ForeColor = UiTheme.TextMain, AutoSize = true, Location = new System.Drawing.Point(18, 18), UseMnemonic = false };
    private readonly TextBox title = AdminUi.Text(maxLength: 200);
    private readonly TextBox genre = AdminUi.Text("Hành động, Hoạt hình…", 80);
    private readonly NumericUpDown duration = AdminUi.Number(1, 600);
    private readonly ComboBox ageRating = ManagerUi.FilterBox(120, "P", "K", "C13", "C16", "C18");
    private readonly DateTimePicker releaseDate = AdminUi.OptionalDate();
    private readonly TextBox posterUrl = AdminUi.Text("/images/posters/… hoặc https://…", MovieMediaLinks.MaxLength);
    private readonly TextBox trailerUrl = AdminUi.Text("https://youtu.be/…", MovieMediaLinks.MaxLength);
    private readonly TextBox castText = new() { Multiline = true, Height = 48, MaxLength = 600, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox synopsis = new() { Multiline = true, Height = 80, ScrollBars = ScrollBars.Vertical };
    private readonly Label errTitle;
    private readonly Label errGenre;
    private readonly Label errReleaseDate;
    private readonly Label errPosterUrl;
    private readonly Label errTrailerUrl;
    private readonly Label errLicenseDates = AdminUi.ErrorLabel();
    private readonly Button save = UiTheme.SuccessButton("LƯU PHIM VÀ BẢN QUYỀN (F2)");

    private readonly Label licenseSection = AdminUi.Section("Cấp phép bản quyền");
    private readonly ComboBox distributor = new() { DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 160 };
    private readonly TextBox contractNumber = AdminUi.Text("Số hợp đồng phát hành", 80);
    private readonly DateTimePicker licenseStart = AdminUi.OptionalDate();
    private readonly DateTimePicker licenseEnd = AdminUi.OptionalDate();
    private readonly ComboBox licenseStatus = ManagerUi.FilterBox(200, LicenseStatuses.Select(s => s.Label).ToArray());
    private readonly Label licenseInfo = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, MaximumSize = new System.Drawing.Size(330, 0) };
    private readonly Button deleteMovie = UiTheme.DangerOutlineButton("Xóa phim khỏi danh mục");
    private readonly Button createMovie = UiTheme.SuccessButton("THÊM PHIM (F2)");

    private AdminMovieDetail? current;
    private int page = 1;
    private int totalPages = 1;
    private int detailRequest;

    internal MovieCatalogView(InternalAdminApiClient api) : base("Quản lý danh mục phim")
    {
        this.api = api;

        // ---- Danh sách ----
        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        search.Width = 220;
        search.Margin = licenseFilter.Margin = new Padding(0, 4, 8, 0);
        var add = AdminUi.Sized(UiTheme.PrimaryButton("+ Thêm phim"), 120);
        toolbar.Controls.AddRange([search, licenseFilter, add]);
        var pager = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
        pager.Controls.AddRange([next, pageLabel, prev]);
        list.Controls.Add(grid);
        list.Controls.Add(pager);
        list.Controls.Add(toolbar);

        // ---- Chi tiết + cấp phép ----
        var detail = AdminUi.Card(dock: DockStyle.Right, size: 470);
        detail.Padding = new Padding(18, 50, 8, 12);
        detail.Controls.Add(detailTitle);
        var stack = AdminUi.ScrollStack(detail);
        errTitle = AdminUi.AddFieldWithError(stack, "Tên phim *", title);
        errGenre = AdminUi.AddFieldWithError(stack, "Thể loại *", genre);
        AdminUi.AddField(stack, "Thời lượng (phút) *", duration);
        AdminUi.AddField(stack, "Phân loại độ tuổi", ageRating);
        errReleaseDate = AdminUi.AddFieldWithError(stack, "Ngày khởi chiếu (bỏ tick nếu chưa có)", releaseDate);
        errPosterUrl = AdminUi.AddFieldWithError(stack, "Poster (URL)", posterUrl);
        errTrailerUrl = AdminUi.AddFieldWithError(stack, "Trailer (URL)", trailerUrl);
        errPosterUrl.MaximumSize = errTrailerUrl.MaximumSize = new System.Drawing.Size(390, 0);
        AdminUi.AddField(stack, "Diễn viên", castText);
        AdminUi.AddField(stack, "Tóm tắt nội dung", synopsis);

        stack.Controls.Add(licenseSection);
        AdminUi.AddField(stack, "Nhà phát hành", distributor);
        AdminUi.AddField(stack, "Số hợp đồng", contractNumber);
        AdminUi.AddField(stack, "Bản quyền từ ngày", licenseStart);
        AdminUi.AddField(stack, "Đến ngày", licenseEnd);
        stack.Controls.Add(errLicenseDates);
        AdminUi.AddField(stack, "Trạng thái cấp phép", licenseStatus);
        licenseInfo.Margin = new Padding(0, 8, 0, 0);
        stack.Controls.Add(licenseInfo);
        AdminUi.AddButton(stack, save, 12);
        AdminUi.AddButton(stack, deleteMovie, 18);
        AdminUi.AddButton(stack, createMovie, 12);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(detail);

        // ---- Sự kiện ----
        AdminUi.OnTypingPaused(search, async () => { page = 1; await ReloadAsync(); });
        licenseFilter.SelectedIndexChanged += async (_, _) => { page = 1; await ReloadAsync(); };
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadAsync(); } };
        add.Click += (_, _) => StartCreate();
        grid.CellClick += async (_, e) => { if (e.RowIndex >= 0) await ShowSelectedAsync(); };
        grid.KeyUp += async (_, e) => { if (e.KeyCode is Keys.Up or Keys.Down) await ShowSelectedAsync(); };
        save.Click += async (_, _) => await SaveAsync();
        createMovie.Click += async (_, _) => await CreateAsync();
        deleteMovie.Click += async (_, _) => await DeleteAsync();
        title.TextChanged += (_, _) => AdminUi.SetError(errTitle, null);
        genre.TextChanged += (_, _) => AdminUi.SetError(errGenre, null);
        posterUrl.TextChanged += (_, _) => ValidateMediaLinks();
        trailerUrl.TextChanged += (_, _) => ValidateMediaLinks();
        releaseDate.ValueChanged += (_, _) =>
        {
            AdminUi.SetError(errReleaseDate, null);
            AdminUi.SetError(errLicenseDates, null);
        };
        licenseStart.ValueChanged += (_, _) => AdminUi.SetError(errLicenseDates, null);
        licenseEnd.ValueChanged += (_, _) => AdminUi.SetError(errLicenseDates, null);

        StartCreate();
    }

    private bool ValidateMediaLinks()
    {
        bool posterValid = MovieMediaLinks.IsPosterValid(posterUrl.Text, current?.PosterUrl);
        bool trailerValid = MovieMediaLinks.IsTrailerValid(trailerUrl.Text, current?.TrailerUrl);
        AdminUi.SetError(errPosterUrl, posterValid ? null : MovieMediaLinks.PosterError);
        AdminUi.SetError(errTrailerUrl, trailerValid ? null : MovieMediaLinks.TrailerError);
        return posterValid && trailerValid;
    }

    protected override async Task LoadDataAsync()
    {
        await LoadDistributorsAsync();
        await ReloadAsync(selectFirst: true);
    }

    private async Task LoadDistributorsAsync()
    {
        AdminDistributorRow[]? rows = null;
        if (await RunAsync(async () => rows = await api.GetDistributorsAsync(CancellationToken.None)) && rows is not null)
        {
            string text = distributor.Text;
            distributor.Items.Clear();
            distributor.Items.AddRange(rows.Select(r => (object)r.Name).ToArray());
            distributor.Text = text;
        }
    }

    private async Task ReloadAsync(int? selectId = null, bool selectFirst = false)
    {
        string? status = licenseFilter.SelectedIndex > 0 ? LicenseStatuses[licenseFilter.SelectedIndex - 1].Code : null;
        AdminMoviePage? result = null;
        if (!await RunAsync(async () => result = await api.GetMoviesAsync(search.Text.Trim(), status, null, page, PageSize, CancellationToken.None)) || result is null)
            return;

        totalPages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)PageSize));
        pageLabel.Text = $"Trang {page}/{totalPages} · {result.Total} phim";
        prev.Enabled = page > 1;
        next.Enabled = page < totalPages;

        grid.Rows.Clear();
        foreach (var m in result.Items)
        {
            int index = grid.Rows.Add(m.Title, m.Genre, m.DurationMinutes, m.AgeRating, m.DistributorName ?? "—",
                Period(m.LicenseStart, m.LicenseEnd), LicenseLabel(m.LicenseStatus), ReleaseLabel(m.ReleaseStatus, m.StoppedByManager),
                $"{m.UpcomingShowtimes}/{m.Showtimes}");
            grid.Rows[index].Tag = m;
            grid.Rows[index].Cells["release"].ToolTipText = ReleaseLabel(m.ReleaseStatus, m.StoppedByManager);
            grid.Rows[index].Cells["licenseStatus"].Style.ForeColor = LicenseColor(m.LicenseStatus);
        }

        grid.ClearSelection();
        var target = selectId is { } id
            ? grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((AdminMovieRow)r.Tag!).Id == id)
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
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminMovieRow row)
            return;
        if (current?.Id == row.Id)
            return;
        int request = ++detailRequest;
        AdminMovieDetail? movie = null;
        if (!await RunAsync(async () => movie = await api.GetMovieAsync(row.Id, CancellationToken.None)) || movie is null)
            return;
        if (request == detailRequest)
            Fill(movie);
    }

    private void Fill(AdminMovieDetail m)
    {
        current = m;
        detailTitle.Text = "CHI TIẾT PHIM & CẤP PHÉP";
        title.Text = m.Title;
        genre.Text = m.Genre;
        duration.Value = Math.Clamp(m.DurationMinutes, (int)duration.Minimum, (int)duration.Maximum);
        ageRating.SelectedItem = m.AgeRating;
        releaseDate.MinDate = m.ReleaseDate is { } release && release < Today
            ? release.ToDateTime(TimeOnly.MinValue) : Today.ToDateTime(TimeOnly.MinValue);
        AdminUi.SetDate(releaseDate, m.ReleaseDate);
        posterUrl.Text = m.PosterUrl ?? "";
        trailerUrl.Text = m.TrailerUrl ?? "";
        castText.Text = m.CastText ?? "";
        synopsis.Text = m.Synopsis ?? "";

        distributor.Text = m.DistributorName ?? "";
        contractNumber.Text = m.ContractNumber ?? "";
        AdminUi.SetDate(licenseStart, m.LicenseStart);
        AdminUi.SetDate(licenseEnd, m.LicenseEnd);
        licenseStatus.SelectedIndex = Math.Max(0, Array.FindIndex(LicenseStatuses, s => s.Code == m.LicenseStatus));
        string approved = m.ApprovedBy is null ? "Chưa có người duyệt."
            : $"Duyệt bởi {m.ApprovedBy}{(m.ApprovedAt is { } at ? " lúc " + AdminUi.LocalTime(at) : "")}.";
        licenseInfo.Text = $"{approved}\nTrạng thái chiếu: {ReleaseLabel(m.ReleaseStatus, m.StoppedByManager)} · {m.UpcomingShowtimes} suất sắp chiếu / {m.Showtimes} suất.";
        deleteMovie.Enabled = m.Showtimes == 0;
        ClearErrors();
        SetCreating(false);
    }

    /// <summary>Thêm phim: nhập cả bản quyền rồi lưu một lần. Phim đã có cũng lưu cả hai phần bằng một nút.</summary>
    private void SetCreating(bool creating)
    {
        createMovie.Visible = creating;
        save.Visible = licenseInfo.Visible = deleteMovie.Visible = !creating;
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
        AdminUi.SetDate(releaseDate, null);
        distributor.Text = "";
        AdminUi.SetDate(licenseStart, null);
        AdminUi.SetDate(licenseEnd, null);
        licenseStatus.SelectedIndex = Array.FindIndex(LicenseStatuses, s => s.Code == AdminLicenseStatus.Approved);
        ClearErrors();
        SetCreating(true);
        title.Focus();
    }

    private void ClearErrors()
    {
        AdminUi.SetError(errTitle, null);
        AdminUi.SetError(errGenre, null);
        AdminUi.SetError(errReleaseDate, null);
        AdminUi.SetError(errPosterUrl, null);
        AdminUi.SetError(errTrailerUrl, null);
        AdminUi.SetError(errLicenseDates, null);
    }

    private AdminMovieInput? ReadInfo()
    {
        ClearErrors();
        bool valid = ValidateMediaLinks();
        if (string.IsNullOrWhiteSpace(title.Text))
        {
            AdminUi.SetError(errTitle, "Vui lòng nhập tên phim.");
            valid = false;
        }
        if (string.IsNullOrWhiteSpace(genre.Text))
        {
            AdminUi.SetError(errGenre, "Vui lòng nhập thể loại phim.");
            valid = false;
        }
        if (AdminUi.DateValue(releaseDate) is { } release && release < Today && release != current?.ReleaseDate)
        {
            AdminUi.SetError(errReleaseDate, "Ngày khởi chiếu không được trước hôm nay.");
            valid = false;
        }
        if (!valid)
            return null;
        return new AdminMovieInput(title.Text.Trim(), genre.Text.Trim(), Blank(synopsis.Text), Blank(castText.Text),
            (short)duration.Value, ageRating.Text, Blank(posterUrl.Text), Blank(trailerUrl.Text), AdminUi.DateValue(releaseDate));
    }

    private async Task CreateAsync()
    {
        var info = ReadInfo();
        var license = ReadLicense(AdminUi.DateValue(releaseDate));
        if (info is null || license is null || !ConfirmNewDistributor(license.DistributorName))
            return;
        AdminMovieDetail? saved = null;
        if (!await RunAsync(async () => saved = await api.CreateMovieAsync(new AdminMovieSaveInput(info, license), CancellationToken.None)) || saved is null)
            return;
        AdminUi.Info(FindForm(), $"Đã thêm phim \"{saved.Title}\" ({LicenseLabel(saved.LicenseStatus)})." + MissingReleaseWarning(saved));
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
        var license = ReadLicense(AdminUi.DateValue(releaseDate));
        if (info is null || license is null || !ConfirmNewDistributor(license.DistributorName))
            return;
        if (license.LicenseStatus is AdminLicenseStatus.Suspended or AdminLicenseStatus.Withdrawn && license.LicenseStatus != movie.LicenseStatus &&
            !AdminUi.Confirm(FindForm(), $"Chuyển phim \"{movie.Title}\" sang {LicenseLabel(license.LicenseStatus)}? Quản lý sẽ không xếp được suất mới cho phim này."))
            return;
        AdminMovieDetail? saved = null;
        if (!await RunAsync(async () => saved = await api.UpdateMovieAsync(movie.Id, new AdminMovieSaveInput(info, license), CancellationToken.None)) || saved is null)
            return;
        AdminUi.Info(FindForm(), $"Đã lưu phim \"{saved.Title}\" ({LicenseLabel(saved.LicenseStatus)})." +
            (saved.StoppedByManager ? "\n\nQuản lý đang ngừng chiếu phim này. Nhờ Quản lý bấm \"Chiếu lại\" nếu muốn chiếu tiếp." : "") +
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
        if (!IsNewDistributor(name) || AdminUi.Confirm(FindForm(),
                $"Nhà phát hành \"{name}\" chưa có trong danh sách. Lưu phim sẽ thêm nhà phát hành mới này.\n\nBấm Không nếu gõ nhầm, rồi chọn lại trong danh sách."))
            return true;
        distributor.Focus();
        return false;
    }

    /// <summary>Phim chưa chốt ngày khởi chiếu vẫn lưu được, chỉ nhắc Admin là Quản lý chưa xếp suất được.</summary>
    private static string MissingReleaseWarning(AdminMovieDetail saved) =>
        saved.LicenseStatus == AdminLicenseStatus.Approved && saved.ReleaseDate is null
            ? "\n\nLưu ý: phim chưa có ngày khởi chiếu nên Quản lý chưa xếp được suất chiếu. Hãy nhập ngày khởi chiếu khi đã chốt lịch."
            : "";

    /// <summary>Đọc phần bản quyền; báo lỗi dưới ô ngày và trả null nếu chưa hợp lệ.</summary>
    private AdminMovieLicenseInput? ReadLicense(DateOnly? release)
    {
        string status = LicenseStatuses[Math.Max(0, licenseStatus.SelectedIndex)].Code;
        DateOnly? from = AdminUi.DateValue(licenseStart), to = AdminUi.DateValue(licenseEnd);
        var input = new AdminMovieLicenseInput(Blank(distributor.Text), Blank(contractNumber.Text), from, to, status);
        // Không sửa bản quyền thì không bắt nhập lại, để phim hết hạn vẫn sửa được thông tin khác.
        bool unchanged = current is { } m && input == new AdminMovieLicenseInput(m.DistributorName, m.ContractNumber,
            m.LicenseStart, m.LicenseEnd, m.LicenseStatus);
        string? problem = unchanged ? release != current!.ReleaseDate && release > to ? "Ngày khởi chiếu không được sau ngày hết hạn bản quyền." : null
            : from is { } a && to is { } b && b < a ? "Ngày hết hạn bản quyền phải sau ngày bắt đầu."
            : to is not null && from is null ? "Có ngày hết hạn thì phải có ngày bắt đầu bản quyền."
            : status == AdminLicenseStatus.Approved && (from is null || to is null) ? "Cho phép chiếu cần có ngày bắt đầu và ngày hết hạn bản quyền."
            : status == AdminLicenseStatus.Approved && to < Today ? "Ngày hết hạn bản quyền đã qua, không thể cho phép chiếu."
            : release > to ? "Ngày khởi chiếu không được sau ngày hết hạn bản quyền."
            : null;
        // Chỉ so khi một trong hai ngày vừa đổi; phim đã khởi chiếu từ trước thì vẫn ký lại bản quyền kỳ mới được.
        bool datesChanged = current is null || release != current.ReleaseDate || from != current.LicenseStart;
        if (problem is null && datesChanged && release >= Today && release < from)
            problem = "Ngày khởi chiếu không được trước ngày bắt đầu bản quyền.";
        AdminUi.SetError(errLicenseDates, problem);
        return problem is null ? input : null;
    }

    private async Task DeleteAsync()
    {
        if (current is not { } movie)
            return;
        if (!AdminUi.Confirm(FindForm(), $"Xóa hẳn phim \"{movie.Title}\" khỏi danh mục? Thao tác không hoàn tác được."))
            return;
        if (!await RunAsync(() => api.DeleteMovieAsync(movie.Id, CancellationToken.None)))
            return;
        StartCreate();
        await ReloadAsync();
    }

    private static string ReleaseLabel(string status, bool stoppedByManager) =>
        stoppedByManager ? "Quản lý đang ngừng chiếu" : ManagerMovieStatus.Display(status);

    internal static string LicenseLabel(string code) =>
        LicenseStatuses.FirstOrDefault(s => s.Code == code).Label ?? code;

    internal static System.Drawing.Color LicenseColor(string code) => code switch
    {
        AdminLicenseStatus.Approved => UiTheme.Success,
        AdminLicenseStatus.Pending => UiTheme.Amber,
        _ => UiTheme.Danger
    };

    internal static string Period(DateOnly? from, DateOnly? to) =>
        from is null && to is null ? "—" : $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}";

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
