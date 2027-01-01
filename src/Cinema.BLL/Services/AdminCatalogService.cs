using System.Text.Json;
using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>
/// Danh mục cấp hệ thống của Admin: thông tin gốc &amp; cấp phép phim, nhà phát hành, tạo/sửa/xóa phòng chiếu.
/// Trạng thái chiếu tự tính theo ngày; Quản lý chỉ ngừng chiếu sớm / chiếu lại (MovieService) và sửa sơ đồ ghế (AuditoriumService).
/// </summary>
public sealed class AdminCatalogService(CinemaDbContext db, AuditoriumRepository rooms)
{
    private static readonly string[] AgeRatings = ["P", "K", "C13", "C16", "C18"];
    private static readonly Regex RoomCodePattern = new("^[A-Z0-9_-]{1,24}$", RegexOptions.Compiled);

    // =====================================================================
    // Phim
    // =====================================================================

    public async Task<AdminMoviePage> MoviesAsync(string? search, string? licenseStatus, string? distributor,
        int page, int size, CancellationToken ct)
    {
        page = Math.Clamp(page, 1, 100_000);
        size = Math.Clamp(size, 1, 100);
        if (!string.IsNullOrWhiteSpace(licenseStatus) && !AdminLicenseStatus.All.Contains(licenseStatus))
            throw BusinessRuleException.Invalid("invalid_license_status", "Trạng thái cấp phép không hợp lệ.");

        DateTime now = DateTime.UtcNow;
        DateOnly today = Today();
        var query = db.Movies.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string text = search.Trim();
            query = query.Where(m => m.Title.Contains(text) || m.Genre.Contains(text));
        }
        if (!string.IsNullOrWhiteSpace(licenseStatus))
            query = query.Where(m => m.LicenseStatus == licenseStatus);
        if (!string.IsNullOrWhiteSpace(distributor))
        {
            string name = distributor.Trim();
            query = query.Where(m => m.DistributorName == name);
        }

        int total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(m => m.Title).ThenBy(m => m.MovieId)
            .Skip((page - 1) * size).Take(size)
            .Select(m => new AdminMovieRow(m.MovieId, m.Title, m.Genre, m.DurationMinutes, m.AgeRating,
                m.DistributorName, m.LicenseStartDate, m.LicenseEndDate, m.LicenseStatus,
                ManagerMovieStatus.Current(m.ReleaseStatus, m.LicenseStatus, m.ReleaseDate, m.LicenseStartDate,
                    m.LicenseEndDate, today),
                db.Showtimes.Count(s => s.MovieId == m.MovieId),
                db.Showtimes.Count(s => s.MovieId == m.MovieId && s.StartsAtUtc > now && s.SalesStatus != "Cancelled"),
                ManagerMovieStatus.StoppedByManager(m.ReleaseStatus, m.LicenseStatus, m.LicenseEndDate, today)))
            .ToListAsync(ct);
        var fields = await db.Movies.AsNoTracking().Select(m => m.Genre).Distinct().ToListAsync(ct);
        var genres = fields.SelectMany(AdminMoviePage.SplitGenres)
            .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        return new AdminMoviePage(rows, total, page, size, genres);
    }

    public async Task<AdminMovieDetail> MovieAsync(int id, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var movie = await db.Movies.AsNoTracking().Include(m => m.ApprovedByUser)
                        .SingleOrDefaultAsync(m => m.MovieId == id, ct)
                    ?? throw MovieNotFound();
        int showtimes = await db.Showtimes.CountAsync(s => s.MovieId == id, ct);
        int upcoming = await UpcomingShowtimesAsync(id, now, ct);
        return Detail(movie, showtimes, upcoming);
    }

    /// <summary>Thêm phim cùng thông tin bản quyền trong một lần lưu.</summary>
    public async Task<AdminMovieDetail> CreateMovieAsync(int actor, AdminMovieSaveInput input, CancellationToken ct)
    {
        ValidateMovie(input?.Movie);
        ValidateLinks(input!.Movie);
        ValidateLicense(input.License, input.Movie.ReleaseDate);
        EnsureReleaseNotBeforeLicense(input.Movie.ReleaseDate, input.License.LicenseStart);
        if (input.Movie.ReleaseDate < Today())
            throw BusinessRuleException.Invalid("invalid_release_date", "Ngày khởi chiếu không được trước hôm nay.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var movie = new Movie
        {
            LicenseStatus = AdminLicenseStatus.Pending,
            ReleaseStatus = ManagerMovieStatus.ComingSoon
        };
        Apply(movie, input.Movie);
        db.Movies.Add(movie);
        await db.SaveChangesAsync(ct);
        Audit(actor, "MovieCreated", "Movie", movie.MovieId.ToString(), new { movie.Title });
        await ApplyLicenseAsync(actor, movie, input.License, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await MovieAsync(movie.MovieId, ct);
    }

    /// <summary>
    /// Lưu thông tin phim và bản quyền trong một lần: hoặc cả hai được lưu, hoặc không phần nào được lưu.
    /// Phần bản quyền không đổi thì không kiểm tra lại, nên phim hết hạn vẫn sửa được tóm tắt, poster…
    /// </summary>
    public async Task<AdminMovieDetail> UpdateMovieAsync(int actor, int id, AdminMovieSaveInput input, CancellationToken ct)
    {
        ValidateMovie(input?.Movie);
        var (info, license) = (input!.Movie, input.License);
        if (license is null)
            throw BusinessRuleException.Invalid("invalid_license", "Thiếu thông tin bản quyền.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.MovieLicense:{id}", ct);
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        ValidateLinks(info, movie);
        DateTime now = DateTime.UtcNow;
        var upcoming = db.Showtimes.Where(s => s.MovieId == id && s.StartsAtUtc > now && s.SalesStatus != "Cancelled");
        bool licenseChanged = license.LicenseStatus != movie.LicenseStatus || license.LicenseStart != movie.LicenseStartDate ||
            license.LicenseEnd != movie.LicenseEndDate || Blank(license.DistributorName) != movie.DistributorName ||
            Blank(license.ContractNumber) != movie.ContractNumber;

        if (info.ReleaseDate != movie.ReleaseDate && info.ReleaseDate < Today())
            throw BusinessRuleException.Invalid("invalid_release_date", "Ngày khởi chiếu mới không được trước hôm nay.");
        if (licenseChanged)
            ValidateLicense(license, info.ReleaseDate);
        else if (info.ReleaseDate != movie.ReleaseDate)
            EnsureReleaseWithinLicense(info.ReleaseDate, license.LicenseEnd);
        // Hai ngày giữ nguyên thì không kiểm tra, để phim cũ vẫn tạm khóa hoặc sửa thông tin khác được.
        if (info.ReleaseDate != movie.ReleaseDate || license.LicenseStart != movie.LicenseStartDate)
            EnsureReleaseNotBeforeLicense(info.ReleaseDate, license.LicenseStart);

        if (info.DurationMinutes != movie.DurationMinutes)
            await EnsureNoneAsync(upcoming, "movie_has_showtimes",
                count => $"Phim còn {count} suất sắp chiếu đã xếp theo thời lượng cũ nên chưa đổi được thời lượng.", ct);
        if (licenseChanged && license.LicenseStatus != AdminLicenseStatus.Approved)
            await EnsureNoneAsync(upcoming, "movie_has_showtimes",
                count => $"Phim còn {count} suất sắp chiếu nên chưa thu hồi cấp phép được.", ct);
        if (info.ReleaseDate != movie.ReleaseDate)
        {
            DateOnly release = info.ReleaseDate ?? DateOnly.MaxValue;
            await EnsureNoneAsync(upcoming.Where(s => DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) < release), "release_window",
                count => $"Có {count} suất sắp chiếu trước ngày khởi chiếu mới.", ct);
        }
        if (licenseChanged && license is { LicenseStatus: AdminLicenseStatus.Approved, LicenseStart: { } firstDay, LicenseEnd: { } lastDay })
            await EnsureNoneAsync(upcoming.Where(s => DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) < firstDay ||
                    DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) > lastDay), "license_window",
                count => $"Có {count} suất sắp chiếu nằm ngoài thời hạn bản quyền mới.", ct);

        Apply(movie, info);
        if (db.Entry(movie).State == EntityState.Modified)
            Audit(actor, "MovieUpdated", "Movie", id.ToString(), new { movie.Title });
        if (licenseChanged)
            await ApplyLicenseAsync(actor, movie, license, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await MovieAsync(id, ct);
    }

    /// <summary>Còn suất thì chặn và trả về đúng các suất đang vướng. Việc hủy suất thuộc về Quản lý.</summary>
    private async Task EnsureNoneAsync(IQueryable<Showtime> blocking, string code, Func<int, string> message, CancellationToken ct)
    {
        var rows = await blocking.ToImpactListAsync(db, ct);
        if (rows.Count > 0)
            throw new ShowtimesBlockingException(code, message(rows.Count) + " Nhờ Quản lý hủy các suất này.", rows);
    }

    /// <summary>Chỉ xóa hẳn được phim chưa từng có suất chiếu; phim đã có suất thì phải ngừng phát hành.</summary>
    public async Task DeleteMovieAsync(int actor, int id, CancellationToken ct)
    {
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        int showtimes = await db.Showtimes.CountAsync(s => s.MovieId == id, ct);
        if (showtimes > 0)
            throw new BusinessRuleException("movie_in_use",
                $"Phim đã có {showtimes} suất chiếu (kể cả suất đã qua) nên không xóa được để giữ lịch sử vé. Hãy chuyển sang Tạm khóa hoặc Ngừng phát hành.");
        db.Movies.Remove(movie);
        Audit(actor, "MovieDeleted", "Movie", id.ToString(), new { movie.Title });
        await db.SaveChangesAsync(ct);
    }

    // =====================================================================
    // Nhà phát hành (bảng Distributors; phim liên kết qua tên trong Movies.DistributorName)
    // =====================================================================

    public async Task<List<AdminDistributorRow>> DistributorsAsync(CancellationToken ct)
    {
        // Tên nhà phát hành đã gõ trên phim từ trước khi có bảng riêng: đưa vào danh mục.
        await db.Database.ExecuteSqlRawAsync("""
            INSERT dbo.Distributors (Name)
            SELECT DISTINCT m.DistributorName FROM dbo.Movies AS m
            WHERE m.DistributorName IS NOT NULL AND LEN(m.DistributorName) > 0
              AND NOT EXISTS (SELECT 1 FROM dbo.Distributors AS d WHERE d.Name = m.DistributorName);
            """, ct);
        var rows = await db.Database.SqlQueryRaw<DistributorSqlRow>("""
            SELECT d.DistributorId AS Id, d.Name, d.ContactName, d.Phone, d.Email, d.Note,
                   (SELECT COUNT(*) FROM dbo.Movies AS m WHERE m.DistributorName = d.Name) AS Movies,
                   (SELECT COUNT(*) FROM dbo.Movies AS m WHERE m.DistributorName = d.Name AND m.LicenseStatus = 'Approved' AND (m.LicenseEndDate IS NULL OR m.LicenseEndDate >= CAST(GETDATE() AS date))) AS ApprovedMovies,
                   (SELECT MAX(m.LicenseEndDate) FROM dbo.Movies AS m WHERE m.DistributorName = d.Name) AS LatestLicenseEnd
            FROM dbo.Distributors AS d
            """).ToListAsync(ct);
        return rows.OrderBy(r => r.Name)
            .Select(r => new AdminDistributorRow(r.Id, r.Name, r.ContactName, r.Phone, r.Email, r.Note, r.Movies,
                r.ApprovedMovies, r.LatestLicenseEnd))
            .ToList();
    }

    public async Task<AdminDistributorRow> CreateDistributorAsync(int actor, AdminDistributorInput input, CancellationToken ct)
    {
        var value = ValidateDistributor(input);
        await EnsureDistributorNameFreeAsync(value.Name, 0, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.Distributors (Name, ContactName, Phone, Email, Note)
            VALUES ({value.Name}, {value.ContactName}, {value.Phone}, {value.Email}, {value.Note});
            """, ct);
        Audit(actor, "DistributorCreated", "Distributor", value.Name, new { value.Name });
        await db.SaveChangesAsync(ct);
        return (await DistributorsAsync(ct)).First(r => r.Name == value.Name);
    }

    /// <summary>Sửa thông tin; đổi tên thì mọi phim đang dùng tên cũ cũng được đổi theo.</summary>
    public async Task<AdminDistributorRow> UpdateDistributorAsync(int actor, int id, AdminDistributorInput input, CancellationToken ct)
    {
        var value = ValidateDistributor(input);
        string oldName = await DistributorNameAsync(id, ct);
        await EnsureDistributorNameFreeAsync(value.Name, id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.Distributors
            SET Name = {value.Name}, ContactName = {value.ContactName}, Phone = {value.Phone}, Email = {value.Email}, Note = {value.Note}
            WHERE DistributorId = {id};
            """, ct);
        int movies = oldName == value.Name ? 0 : await db.Movies.Where(m => m.DistributorName == oldName)
            .ExecuteUpdateAsync(update => update.SetProperty(m => m.DistributorName, value.Name), ct);
        Audit(actor, "DistributorUpdated", "Distributor", value.Name, new { From = oldName, To = value.Name, Movies = movies });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (await DistributorsAsync(ct)).First(r => r.Id == id);
    }

    /// <summary>Chỉ xóa được nhà phát hành chưa gắn với phim nào.</summary>
    public async Task DeleteDistributorAsync(int actor, int id, CancellationToken ct)
    {
        string name = await DistributorNameAsync(id, ct);
        int movies = await db.Movies.CountAsync(m => m.DistributorName == name, ct);
        if (movies > 0)
            throw new BusinessRuleException("distributor_in_use",
                $"Nhà phát hành đang gắn với {movies} phim. Hãy đổi nhà phát hành của các phim đó trước khi xóa.");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.Distributors WHERE DistributorId = {id};", ct);
        Audit(actor, "DistributorDeleted", "Distributor", name, new { name });
        await db.SaveChangesAsync(ct);
    }

    private async Task<string> DistributorNameAsync(int id, CancellationToken ct) =>
        (await db.Database.SqlQuery<string>($"SELECT Name AS [Value] FROM dbo.Distributors WHERE DistributorId = {id}")
            .ToListAsync(ct)).FirstOrDefault()
        ?? throw BusinessRuleException.NotFound("distributor_not_found", "Không tìm thấy nhà phát hành.");

    private async Task EnsureDistributorNameFreeAsync(string name, int ignoreId, CancellationToken ct)
    {
        var ids = await db.Database.SqlQuery<int>(
                $"SELECT DistributorId AS [Value] FROM dbo.Distributors WHERE Name = {name} AND DistributorId <> {ignoreId}")
            .ToListAsync(ct);
        if (ids.Count > 0)
            throw new BusinessRuleException("distributor_exists", $"Nhà phát hành \"{name}\" đã tồn tại.");
    }

    private static AdminDistributorInput ValidateDistributor(AdminDistributorInput? input)
    {
        string name = input?.Name?.Trim() ?? "";
        if (name.Length is 0 or > 160)
            throw BusinessRuleException.Invalid("invalid_distributor", "Tên nhà phát hành không được trống và tối đa 160 ký tự.");
        string? phone = Blank(input!.Phone);
        if (phone is not null && !Regex.IsMatch(phone, "^0[0-9]{9}$"))
            throw BusinessRuleException.Invalid("invalid_phone", "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
        string? email = Blank(input.Email);
        if (email is not null && (email.Length > 254 || !System.Net.Mail.MailAddress.TryCreate(email, out _)))
            throw BusinessRuleException.Invalid("invalid_email", "Email không hợp lệ.");
        if (Length(input.ContactName) > 120 || Length(input.Note) > 500)
            throw BusinessRuleException.Invalid("invalid_distributor", "Người liên hệ tối đa 120 ký tự, ghi chú tối đa 500 ký tự.");
        return new AdminDistributorInput(name, Blank(input.ContactName), phone, email, Blank(input.Note));
    }

    /// <summary>Dòng đọc thô từ bảng Distributors (EF SqlQueryRaw cần kiểu có thuộc tính trùng tên cột).</summary>
    internal sealed class DistributorSqlRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? ContactName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Note { get; set; }
        public int Movies { get; set; }
        public int ApprovedMovies { get; set; }
        public DateOnly? LatestLicenseEnd { get; set; }
    }

    // =====================================================================
    // Phòng chiếu
    // =====================================================================

    public async Task<ManagerAuditoriumRow> CreateAuditoriumAsync(int actor, AdminAuditoriumInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_room", "Thiếu thông tin phòng chiếu.");
        string code = string.IsNullOrWhiteSpace(input.Code) ? await NextAuditoriumCodeAsync(ct) : input.Code.Trim().ToUpperInvariant();
        string name = (input.Name ?? "").Trim();
        if (!RoomCodePattern.IsMatch(code))
            throw BusinessRuleException.Invalid("invalid_room_code", "Mã phòng chỉ gồm chữ in hoa, số, '-' hoặc '_' (tối đa 24 ký tự).");
        if (name.Length is 0 or > 100)
            throw BusinessRuleException.Invalid("invalid_room_name", "Tên phòng không được trống và tối đa 100 ký tự.");
        if (input.Rows is < 1 or > 26 || input.Columns is < 1 or > 40)
            throw BusinessRuleException.Invalid("invalid_room_size", "Phòng có 1–26 hàng (A–Z) và 1–40 cột.");
        if (input.SweetboxRows < 0 || input.SweetboxRows >= input.Rows)
            throw BusinessRuleException.Invalid("invalid_sweetbox_rows", "Số hàng ghế đôi phải nhỏ hơn tổng số hàng.");
        if (input.SweetboxRows > 0 && input.Columns < 2)
            throw BusinessRuleException.Invalid("invalid_sweetbox_rows", "Ghế đôi cần ít nhất 2 cột.");
        bool hasVip = input.VipFromRow != 0; // 0 = phòng không có hàng VIP
        int firstSweetboxRow = input.Rows - input.SweetboxRows + 1;
        if (hasVip && (input.VipFromRow < 1 || input.VipToRow < input.VipFromRow || input.VipToRow >= firstSweetboxRow))
            throw BusinessRuleException.Invalid("invalid_vip_rows", "Hàng VIP phải nằm trước các hàng ghế đôi, và \"đến hàng\" không được nhỏ hơn \"từ hàng\".");
        if (await db.Auditoriums.AnyAsync(a => a.AuditoriumCode == code, ct))
            throw new BusinessRuleException("room_code_exists", $"Mã phòng {code} đã tồn tại.");

        var room = new Auditorium
        {
            AuditoriumCode = code,
            AuditoriumName = name,
            Supports3D = input.Supports3D,
            RowCount = input.Rows,
            ColumnCount = input.Columns,
            IsActive = true
        };
        for (short row = 1; row <= input.Rows; row++)
        {
            string seatType = row >= firstSweetboxRow ? "Sweetbox"
                : hasVip && row >= input.VipFromRow && row <= input.VipToRow ? "VIP"
                : "Standard";
            // Ghế đôi chiếm 2 cột: đặt ở cột lẻ, bỏ cột cuối nếu không đủ chỗ.
            for (short column = 1; column <= input.Columns; column += (short)(seatType == "Sweetbox" ? 2 : 1))
            {
                if (seatType == "Sweetbox" && column + 1 > input.Columns)
                    break;
                room.Seats.Add(new Seat
                {
                    SeatCode = $"{(char)('A' + row - 1)}{column:00}",
                    RowNumber = row,
                    ColumnNumber = column,
                    SeatType = seatType,
                    IsActive = true
                });
            }
        }

        db.Auditoriums.Add(room);
        await db.SaveChangesAsync(ct);
        Audit(actor, "AuditoriumCreated", "Auditorium", code,
            new { name, input.Rows, input.Columns, Seats = room.Seats.Count });
        await db.SaveChangesAsync(ct);
        return await rooms.RoomRowAsync(room.AuditoriumId, ct);
    }

    public async Task<ManagerAuditoriumRow> UpdateAuditoriumAsync(int actor, int id, AdminAuditoriumUpdateInput input, CancellationToken ct)
    {
        string name = (input?.Name ?? "").Trim();
        if (name.Length is 0 or > 100)
            throw BusinessRuleException.Invalid("invalid_room_name", "Tên phòng không được trống và tối đa 100 ký tự.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Cùng khóa với lúc Quản lý tạo suất, để hai người bấm cùng lúc không lọt suất vào phòng vừa chuyển bảo trì.
        await AuditoriumService.LockLayoutAsync(db, id, ct);
        var room = await db.Auditoriums.SingleOrDefaultAsync(a => a.AuditoriumId == id, ct) ?? throw RoomNotFound();
        DateTime now = DateTime.UtcNow;
        var showtimes = db.Showtimes.Where(s => s.AuditoriumId == id && s.SalesStatus != "Cancelled");

        if (room.Supports3D && !input!.Supports3D)
            await EnsureNoneAsync(showtimes.Where(s => s.FormatCode == "3D" && s.StartsAtUtc > now), "room_has_3d_showtimes",
                count => $"Phòng còn {count} suất 3D sắp chiếu nên chưa thể bỏ hỗ trợ 3D.", ct);
        if (room.IsActive && !input!.IsActive)
            await EnsureNoneAsync(showtimes.Where(s => s.EndsAtUtc > now), "room_has_showtimes",
                count => $"Phòng còn {count} suất đang chiếu hoặc sắp chiếu nên chưa chuyển sang bảo trì được.", ct);

        var before = Snapshot(room);
        await ResizeAsync(room, input!.Rows ?? room.RowCount, input.Columns ?? room.ColumnCount, ct);
        room.AuditoriumName = name;
        room.Supports3D = input.Supports3D;
        room.IsActive = input.IsActive;
        Audit(actor, "AuditoriumUpdated", "Auditorium", room.AuditoriumCode, new { name, changes = AuditDetails.Diff(before, Snapshot(room)) });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await rooms.RoomRowAsync(id, ct);
    }

    private static (string, object?)[] Snapshot(Auditorium room) =>
    [
        ("Tên phòng", room.AuditoriumName), ("Hỗ trợ 3D", room.Supports3D),
        ("Trạng thái", room.IsActive ? "Hoạt động" : "Bảo trì"), ("Số hàng", room.RowCount), ("Số cột", room.ColumnCount)
    ];

    /// <summary>
    /// Đổi số hàng, số cột của phòng chưa từng có suất chiếu. Loại ghế và ghế khóa đã chỉnh được giữ lại,
    /// các hàng ghế đôi ở cuối phòng vẫn nằm cuối, hàng thêm mới là ghế thường.
    /// </summary>
    private async Task ResizeAsync(Auditorium room, short rows, short columns, CancellationToken ct)
    {
        if (rows == room.RowCount && columns == room.ColumnCount)
            return;
        if (rows is < 1 or > 26 || columns is < 1 or > 40)
            throw BusinessRuleException.Invalid("invalid_room_size", "Phòng có 1–26 hàng (A–Z) và 1–40 cột.");
        if (await db.Showtimes.AnyAsync(s => s.AuditoriumId == room.AuditoriumId, ct))
            throw new BusinessRuleException("room_in_use", "Phòng đã có suất chiếu nên không đổi được số hàng và số cột.");

        var layout = await rooms.SeatMapAsync(room.AuditoriumId, ct) ?? throw RoomNotFound();
        var old = layout.Seats.ToLookup(seat => seat.Row);
        int coupleRows = 0;
        while (coupleRows < room.RowCount && old[room.RowCount - coupleRows] is var last && last.Any() &&
               last.All(seat => seat.SeatType == "Sweetbox"))
            coupleRows++;
        if (coupleRows > 0 && (coupleRows >= rows || columns < 2))
            throw BusinessRuleException.Invalid("invalid_room_size",
                $"Phòng đang có {coupleRows} hàng ghế đôi ở cuối nên cần ít nhất {coupleRows + 1} hàng và 2 cột.");

        var seats = new List<Seat>();
        for (int row = 1; row <= rows; row++)
        {
            int source = row > rows - coupleRows ? row - rows + room.RowCount
                : row <= room.RowCount - coupleRows ? row : 0;
            var kept = old[source].Where(seat => seat.Column + seat.ColumnSpan - 1 <= columns).ToList();
            string type = kept.MaxBy(seat => seat.Column)?.SeatType ?? (row > rows - coupleRows ? "Sweetbox" : "Standard");
            int span = type == "Sweetbox" ? 2 : 1;
            foreach (var seat in kept)
                Add(row, seat.Column, seat.SeatType, seat.IsActive);
            for (int column = kept.Select(seat => seat.Column + seat.ColumnSpan).DefaultIfEmpty(1).Max();
                 column + span - 1 <= columns; column += span)
                Add(row, column, type, true);
        }

        await db.Seats.Where(s => s.AuditoriumId == room.AuditoriumId).ExecuteDeleteAsync(ct);
        db.Seats.AddRange(seats);
        room.RowCount = rows;
        room.ColumnCount = columns;

        void Add(int row, int column, string type, bool active) => seats.Add(new Seat
        {
            AuditoriumId = room.AuditoriumId, SeatCode = $"{(char)('A' + row - 1)}{column:00}", RowNumber = (short)row,
            ColumnNumber = (short)column, SeatType = type, IsActive = active
        });
    }

    /// <summary>Chỉ xóa được phòng chưa từng có suất chiếu (kèm toàn bộ ghế); phòng đã dùng thì chuyển sang bảo trì.</summary>
    public async Task DeleteAuditoriumAsync(int actor, int id, CancellationToken ct)
    {
        var room = await db.Auditoriums.SingleOrDefaultAsync(a => a.AuditoriumId == id, ct) ?? throw RoomNotFound();
        int showtimes = await db.Showtimes.CountAsync(s => s.AuditoriumId == id, ct);
        if (showtimes > 0)
            throw new BusinessRuleException("room_in_use",
                $"Phòng đã có {showtimes} suất chiếu (kể cả suất đã qua) nên không xóa được để giữ lịch sử vé. Hãy chuyển phòng sang Bảo trì.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Seats.Where(s => s.AuditoriumId == id).ExecuteDeleteAsync(ct);
        db.Auditoriums.Remove(room);
        Audit(actor, "AuditoriumDeleted", "Auditorium", room.AuditoriumCode, new { room.AuditoriumName });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    // =====================================================================
    // Tiện ích
    // =====================================================================

    /// <summary>Mã phòng kế tiếp theo dạng P01, P02… (bỏ qua mã đặt tay không theo dạng này).</summary>
    public async Task<string> NextAuditoriumCodeAsync(CancellationToken ct)
    {
        var codes = await db.Auditoriums.AsNoTracking().Select(a => a.AuditoriumCode).ToListAsync(ct);
        int next = codes.Select(code => code.Length > 1 && code[0] == 'P' && int.TryParse(code.Substring(1), out int number) ? number : 0)
            .DefaultIfEmpty(0).Max() + 1;
        return $"P{next:00}";
    }

    private Task<int> UpcomingShowtimesAsync(int movieId, DateTime now, CancellationToken ct) =>
        db.Showtimes.CountAsync(s => s.MovieId == movieId && s.StartsAtUtc > now && s.SalesStatus != "Cancelled", ct);

    private static void ValidateMovie(AdminMovieInput? input)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Genre))
            throw BusinessRuleException.Invalid("invalid_movie", "Cần nhập tên phim và thể loại.");
        if (input.Title.Trim().Length > 200 || input.Genre.Trim().Length > 80 || Length(input.CastText) > 600 ||
            Length(input.PosterUrl) > MovieMediaLinks.MaxLength || Length(input.TrailerUrl) > MovieMediaLinks.MaxLength)
            throw BusinessRuleException.Invalid("invalid_movie",
                "Tên phim tối đa 200 ký tự, thể loại 80, diễn viên 600, đường dẫn poster/trailer 1000.");
        if (input.DurationMinutes is < 1 or > 600)
            throw BusinessRuleException.Invalid("invalid_duration", "Thời lượng phải từ 1 đến 600 phút.");
        if (!AgeRatings.Contains(input.AgeRating))
            throw BusinessRuleException.Invalid("invalid_age_rating", "Phân loại độ tuổi chỉ gồm P, K, C13, C16, C18.");
    }

    private static void ValidateLinks(AdminMovieInput input, Movie? saved = null)
    {
        if (!MovieMediaLinks.IsPosterValid(input.PosterUrl, saved?.PosterUrl))
            throw BusinessRuleException.Invalid("invalid_url", MovieMediaLinks.PosterError);
        if (!MovieMediaLinks.IsTrailerValid(input.TrailerUrl, saved?.TrailerUrl))
            throw BusinessRuleException.Invalid("invalid_url", MovieMediaLinks.TrailerError);
    }

    private static void ValidateLicense(AdminMovieLicenseInput? input, DateOnly? releaseDate)
    {
        if (input is null || !AdminLicenseStatus.All.Contains(input.LicenseStatus))
            throw BusinessRuleException.Invalid("invalid_license_status", "Trạng thái cấp phép không hợp lệ.");
        if (input.LicenseEnd is not null && input.LicenseStart is null)
            throw BusinessRuleException.Invalid("invalid_license_dates", "Có ngày hết hạn thì phải có ngày bắt đầu bản quyền.");
        if (input.LicenseStart is { } from && input.LicenseEnd is { } to && to < from)
            throw BusinessRuleException.Invalid("invalid_license_dates", "Ngày hết hạn phải sau ngày bắt đầu.");
        if (input.LicenseStatus == AdminLicenseStatus.Approved && (input.LicenseStart is null || input.LicenseEnd is null))
            throw BusinessRuleException.Invalid("license_dates_required", "Cấp phép chiếu cần có ngày bắt đầu và ngày hết hạn bản quyền.");
        if (Length(input.DistributorName) > 160 || Length(input.ContractNumber) > 80)
            throw BusinessRuleException.Invalid("invalid_license", "Tên nhà phát hành tối đa 160 ký tự, số hợp đồng tối đa 80 ký tự.");
        if (input.LicenseStatus == AdminLicenseStatus.Approved && input.LicenseEnd is { } end && end < Today())
            throw BusinessRuleException.Invalid("license_expired", "Ngày hết hạn bản quyền đã qua, không thể cấp phép chiếu.");
        EnsureReleaseWithinLicense(releaseDate, input.LicenseEnd);
    }

    private static void EnsureReleaseWithinLicense(DateOnly? releaseDate, DateOnly? licenseEnd)
    {
        if (releaseDate > licenseEnd)
            throw BusinessRuleException.Invalid("release_after_license", "Ngày khởi chiếu không được sau ngày hết hạn bản quyền.");
    }

    /// <summary>Phim đã khởi chiếu từ trước được bỏ qua, để ký lại bản quyền với kỳ hạn mới.</summary>
    private static void EnsureReleaseNotBeforeLicense(DateOnly? releaseDate, DateOnly? licenseStart)
    {
        if (releaseDate >= Today() && releaseDate < licenseStart)
            throw BusinessRuleException.Invalid("release_before_license", "Ngày khởi chiếu không được trước ngày bắt đầu bản quyền.");
    }

    private async Task ApplyLicenseAsync(int actor, Movie movie, AdminMovieLicenseInput input, CancellationToken ct)
    {
        if (Blank(input.DistributorName) is { } distributorName)
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                IF NOT EXISTS (SELECT 1 FROM dbo.Distributors WHERE Name = {distributorName})
                    INSERT dbo.Distributors (Name) VALUES ({distributorName});
                """, ct);

        string oldStatus = movie.LicenseStatus;
        movie.DistributorName = Blank(input.DistributorName);
        movie.ContractNumber = Blank(input.ContractNumber);
        movie.LicenseStartDate = input.LicenseStart;
        movie.LicenseEndDate = input.LicenseEnd;
        movie.LicenseStatus = input.LicenseStatus;
        if (input.LicenseStatus == AdminLicenseStatus.Approved && oldStatus != AdminLicenseStatus.Approved)
        {
            movie.ApprovedByUserId = actor;
            movie.ApprovedAtUtc = TruncateSeconds(DateTime.UtcNow);
        }
        else if (input.LicenseStatus == AdminLicenseStatus.Pending)
        {
            // CK_Movies_Status: người duyệt và thời điểm duyệt cùng có hoặc cùng trống.
            movie.ApprovedByUserId = null;
            movie.ApprovedAtUtc = null;
        }

        Audit(actor, "MovieLicenseUpdated", "Movie", movie.MovieId.ToString(),
            new { movie.Title, From = oldStatus, To = input.LicenseStatus, input.LicenseStart, input.LicenseEnd });
    }

    private static void Apply(Movie movie, AdminMovieInput input)
    {
        movie.Title = input.Title.Trim();
        movie.Genre = input.Genre.Trim();
        movie.Synopsis = Blank(input.Synopsis);
        movie.CastText = Blank(input.CastText);
        movie.DurationMinutes = input.DurationMinutes;
        movie.AgeRating = input.AgeRating;
        movie.PosterUrl = Blank(input.PosterUrl);
        movie.TrailerUrl = Blank(input.TrailerUrl);
        movie.ReleaseDate = input.ReleaseDate;
    }

    private static AdminMovieDetail Detail(Movie m, int showtimes, int upcoming) => new(
        m.MovieId, m.Title, m.Genre, m.Synopsis, m.CastText, m.DurationMinutes, m.AgeRating, m.PosterUrl, m.TrailerUrl,
        m.ReleaseDate, m.DistributorName, m.ContractNumber, m.LicenseStartDate, m.LicenseEndDate, m.LicenseStatus,
        m.StatusOn(Today()), m.ApprovedByUser?.DisplayName,
        m.ApprovedAtUtc is { } approved ? new DateTimeOffset(DateTime.SpecifyKind(approved, DateTimeKind.Utc)) : null,
        showtimes, upcoming, ManagerMovieStatus.StoppedByManager(m.ReleaseStatus, m.LicenseStatus, m.LicenseEndDate, Today()));

    private void Audit(int actor, string action, string type, string key, object details) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = type, EntityKey = key,
            DetailsJson = AuditDetails.Json(details), OccurredAtUtc = DateTime.UtcNow
        });

    private static DateOnly Today() => CinemaLocalTime.DateOf(DateTime.UtcNow);

    private static DateTime TruncateSeconds(DateTime value) =>
        new(value.Ticks - value.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int Length(string? value) => value?.Trim().Length ?? 0;
    private static BusinessRuleException MovieNotFound() => BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
    private static BusinessRuleException RoomNotFound() => BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");
}
