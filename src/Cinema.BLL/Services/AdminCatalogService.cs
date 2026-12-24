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
                db.Showtimes.Count(s => s.MovieId == m.MovieId && s.StartsAtUtc > now && s.SalesStatus != "Cancelled")))
            .ToListAsync(ct);
        return new AdminMoviePage(rows, total, page, size);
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
    public async Task<AdminMovieDetail> CreateMovieAsync(int actor, AdminMovieCreateInput input, CancellationToken ct)
    {
        ValidateMovie(input?.Movie);
        ValidateLicense(input!.License, input.Movie.ReleaseDate);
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

    public async Task<AdminMovieDetail> UpdateMovieAsync(int actor, int id, AdminMovieInput input, CancellationToken ct)
    {
        ValidateMovie(input);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.MovieLicense:{id}", ct);
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        if (input.ReleaseDate != movie.ReleaseDate)
        {
            if (input.ReleaseDate < Today())
                throw BusinessRuleException.Invalid("invalid_release_date", "Ngày khởi chiếu mới không được trước hôm nay.");
            EnsureReleaseWithinLicense(input.ReleaseDate, movie.LicenseEndDate);
            DateTime now = DateTime.UtcNow;
            DateOnly firstDay = input.ReleaseDate ?? DateOnly.MaxValue;
            if (await db.Showtimes.AnyAsync(s => s.MovieId == id && s.StartsAtUtc > now && s.SalesStatus != "Cancelled" &&
                    DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) < firstDay, ct))
                throw new BusinessRuleException("release_window", "Có suất sắp chiếu trước ngày khởi chiếu mới. Hãy để Quản lý hủy các suất đó trước.");
        }
        if (movie.DurationMinutes != input.DurationMinutes)
        {
            int upcoming = await UpcomingShowtimesAsync(id, DateTime.UtcNow, ct);
            if (upcoming > 0)
                throw new BusinessRuleException("movie_has_showtimes",
                    $"Phim còn {upcoming} suất sắp chiếu đã xếp theo thời lượng cũ. Hãy hủy các suất đó trước khi đổi thời lượng.");
        }
        Apply(movie, input);
        Audit(actor, "MovieUpdated", "Movie", id.ToString(), new { movie.Title });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await MovieAsync(id, ct);
    }

    /// <summary>Cấp phép / tạm khóa / ngừng phát hành và cập nhật thông tin bản quyền.</summary>
    public async Task<AdminMovieDetail> UpdateLicenseAsync(int actor, int id, AdminMovieLicenseInput input, CancellationToken ct)
    {
        ValidateLicense(input, null);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.MovieLicense:{id}", ct);
        DateTime now = DateTime.UtcNow;
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        if (input.LicenseStatus is AdminLicenseStatus.Suspended or AdminLicenseStatus.Withdrawn or AdminLicenseStatus.Pending)
        {
            int upcoming = await UpcomingShowtimesAsync(id, now, ct);
            if (upcoming > 0)
                throw new BusinessRuleException("movie_has_showtimes",
                    $"Phim còn {upcoming} suất sắp chiếu. Hãy để Quản lý hủy các suất đó trước khi thu hồi cấp phép.");
        }
        EnsureReleaseWithinLicense(movie.ReleaseDate, input.LicenseEnd);
        if (input.LicenseStatus == AdminLicenseStatus.Approved && input.LicenseStart is { } firstDay &&
            input.LicenseEnd is { } lastDay && await db.Showtimes.AnyAsync(s => s.MovieId == id &&
                s.StartsAtUtc > now && s.SalesStatus != "Cancelled" &&
                (DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) < firstDay ||
                 DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) > lastDay), ct))
            throw new BusinessRuleException("license_window", "Có suất sắp chiếu nằm ngoài thời hạn bản quyền mới. Hãy hủy các suất đó trước.");
        await ApplyLicenseAsync(actor, movie, input, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await MovieAsync(id, ct);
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
        bool hasVip = input.VipFromRow > 0 || input.VipToRow > 0;
        int firstSweetboxRow = input.Rows - input.SweetboxRows + 1;
        if (hasVip && (input.VipFromRow < 1 || input.VipToRow < input.VipFromRow || input.VipToRow >= firstSweetboxRow))
            throw BusinessRuleException.Invalid("invalid_vip_rows", "Khoảng hàng VIP không hợp lệ hoặc chồng lên hàng ghế đôi.");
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
        var room = await db.Auditoriums.SingleOrDefaultAsync(a => a.AuditoriumId == id, ct) ?? throw RoomNotFound();
        DateTime now = DateTime.UtcNow;

        if (room.Supports3D && !input!.Supports3D)
        {
            int upcoming3D = await db.Showtimes.CountAsync(s => s.AuditoriumId == id && s.FormatCode == "3D" &&
                                                                s.StartsAtUtc > now && s.SalesStatus != "Cancelled", ct);
            if (upcoming3D > 0)
                throw new BusinessRuleException("room_has_3d_showtimes",
                    $"Phòng còn {upcoming3D} suất 3D sắp chiếu nên chưa thể bỏ hỗ trợ 3D.");
        }
        if (room.IsActive && !input!.IsActive)
        {
            int upcoming = await db.Showtimes.CountAsync(s => s.AuditoriumId == id &&
                                                             s.StartsAtUtc > now && s.SalesStatus != "Cancelled", ct);
            if (upcoming > 0)
                throw new BusinessRuleException("room_has_showtimes",
                    $"Phòng còn {upcoming} suất sắp chiếu. Hãy hủy hoặc dời các suất đó trước khi chuyển sang bảo trì.");
        }

        room.AuditoriumName = name;
        room.Supports3D = input!.Supports3D;
        room.IsActive = input.IsActive;
        Audit(actor, "AuditoriumUpdated", "Auditorium", room.AuditoriumCode, new { name, input.Supports3D, input.IsActive });
        await db.SaveChangesAsync(ct);
        return await rooms.RoomRowAsync(id, ct);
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
            Length(input.PosterUrl) > 1000 || Length(input.TrailerUrl) > 1000)
            throw BusinessRuleException.Invalid("invalid_movie",
                "Tên phim tối đa 200 ký tự, thể loại 80, diễn viên 600, đường dẫn poster/trailer 1000.");
        if (input.DurationMinutes is < 1 or > 600)
            throw BusinessRuleException.Invalid("invalid_duration", "Thời lượng phải từ 1 đến 600 phút.");
        if (!AgeRatings.Contains(input.AgeRating))
            throw BusinessRuleException.Invalid("invalid_age_rating", "Phân loại độ tuổi chỉ gồm P, K, C13, C16, C18.");
        foreach (string? url in new[] { input.PosterUrl, input.TrailerUrl })
            if (!string.IsNullOrWhiteSpace(url) &&
                !(Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
                throw BusinessRuleException.Invalid("invalid_url", "Đường dẫn poster/trailer phải bắt đầu bằng http:// hoặc https://.");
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
        if (input.LicenseStatus == AdminLicenseStatus.Withdrawn)
            movie.ReleaseStatus = ManagerMovieStatus.Stopped;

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
        showtimes, upcoming);

    private void Audit(int actor, string action, string type, string key, object details) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = type, EntityKey = key,
            DetailsJson = JsonSerializer.Serialize(details), OccurredAtUtc = DateTime.UtcNow
        });

    private static DateOnly Today() => CinemaLocalTime.DateOf(DateTime.UtcNow);

    private static DateTime TruncateSeconds(DateTime value) =>
        new(value.Ticks - value.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int Length(string? value) => value?.Trim().Length ?? 0;
    private static BusinessRuleException MovieNotFound() => BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
    private static BusinessRuleException RoomNotFound() => BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");
}
