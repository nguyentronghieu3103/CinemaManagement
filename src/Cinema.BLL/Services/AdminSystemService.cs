using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Cinema.BLL.Services;

/// <summary>
/// Quản trị cơ sở dữ liệu cho Admin: kiểm tra toàn vẹn, dọn dữ liệu rác, sao lưu và phục hồi (SQL Server BACKUP/RESTORE).
/// Sao lưu ghi file .bak trên máy chạy SQL Server; lịch sử lấy từ msdb nên không cần quyền đọc thư mục của web.
/// </summary>
public sealed class AdminSystemService(CinemaDbContext db, IPasswordHasher<UserAccount> hasher, IConfiguration configuration)
{
    private static readonly TimeSpan StaleOrderAge = TimeSpan.FromHours(24);
    private const int SchemaVersion = 17;
    private const string BackupDescription = "Storyline Cinema schema 17";

    // =====================================================================
    // Bảo trì dữ liệu
    // =====================================================================

    public async Task<AdminIntegrityReport> IntegrityAsync(CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        DateTime staleBefore = now - StaleOrderAge;

        int expiredHolds = await db.ShowtimeSeats.CountAsync(s => s.HeldByOrderId != null && s.HoldUntilUtc < now, ct);
        int staleOrders = await db.Orders.CountAsync(o =>
            (o.Status == "Draft" || o.Status == "PendingPayment") && o.CreatedAtUtc < staleBefore &&
            !db.Tickets.Any(t => t.OrderId == o.OrderId && t.CancelledAtUtc == null), ct);
        var unusedTickets = db.Tickets.Where(t => t.CancelledAtUtc == null && t.CheckedInAtUtc == null);
        int ticketsWithoutPayment = await unusedTickets.CountAsync(t => t.OrderNavigation.Status != "Paid" &&
            t.OrderNavigation.Status != "Refunded", ct);
        int ticketsOnCancelledShowtimes = await unusedTickets.CountAsync(t =>
            t.OrderNavigation.Showtime.SalesStatus == "Cancelled" && t.OrderNavigation.Status == "Paid" &&
            !t.OrderNavigation.PaymentNeedsReview && !t.OrderNavigation.RefundRequests.Any(r => r.IsDisruption &&
                (r.Status == "Pending" || r.Status == "Approved")), ct);
        int unlicensedShowtimes = await db.Showtimes.CountAsync(s => s.StartsAtUtc > now && s.SalesStatus != "Cancelled" &&
            db.Movies.Any(m => m.MovieId == s.MovieId && m.LicenseStatus != AdminLicenseStatus.Approved), ct);
        int inactiveRoomShowtimes = await db.Showtimes.CountAsync(s => s.StartsAtUtc > now && s.SalesStatus != "Cancelled" &&
            db.Auditoriums.Any(a => a.AuditoriumId == s.AuditoriumId && !a.IsActive), ct);
        int activeAdmins = await db.UserAccounts.CountAsync(u => u.RoleCode == "Admin" && u.IsActive, ct);

        var items = new List<AdminIntegrityCheck>
        {
            Check("expired_holds", "Ghế đang giữ đã quá hạn", expiredHolds, "Warning",
                "Ghế bị giữ cho đơn nháp nhưng đã hết thời gian giữ. Dọn dẹp sẽ trả ghế về trạng thái trống.", true),
            Check("stale_orders", "Đơn nháp/chờ thanh toán quá 24 giờ", staleOrders, "Warning",
                "Đơn chưa thanh toán, không có vé, tạo cách đây hơn 24 giờ. Dọn dẹp sẽ chuyển sang Đã hủy.", true),
            Check("tickets_without_payment", "Vé còn hiệu lực nhưng đơn chưa thanh toán", ticketsWithoutPayment, "Error",
                "Vé chưa hủy thuộc đơn không ở trạng thái Đã thanh toán. Cần kiểm tra thủ công.", false),
            Check("tickets_on_cancelled_showtimes", "Vé còn hiệu lực ở suất đã hủy", ticketsOnCancelledShowtimes, "Error",
                "Suất chiếu đã hủy nhưng vé chưa được hủy/hoàn tiền. Cần xử lý hoàn vé.", false),
            Check("unlicensed_showtimes", "Suất sắp chiếu của phim chưa/không còn được cấp phép", unlicensedShowtimes, "Warning",
                "Phim đang Chờ duyệt, Tạm khóa hoặc Ngừng phát hành nhưng vẫn còn suất sắp chiếu.", false),
            Check("inactive_room_showtimes", "Suất sắp chiếu ở phòng đang bảo trì", inactiveRoomShowtimes, "Warning",
                "Phòng đã chuyển sang bảo trì nhưng vẫn còn suất chưa hủy.", false),
            new("active_admins", "Tài khoản Admin đang hoạt động", activeAdmins, activeAdmins > 0 ? "Ok" : "Error",
                activeAdmins > 0 ? "Hệ thống có ít nhất một Admin." : "Không còn Admin nào đang hoạt động!", false)
        };
        return new AdminIntegrityReport(DateTimeOffset.UtcNow, await DatabaseSizeMbAsync(ct), items);
    }

    /// <summary>Trả ghế giữ quá hạn và hủy đơn nháp/chờ thanh toán quá 24 giờ không có vé. Cần nhập lại mật khẩu.</summary>
    public async Task<AdminCleanupResult> CleanupAsync(int actor, AdminReauthInput input, CancellationToken ct)
    {
        await ReauthenticateAsync(actor, input, ct);
        DateTime now = DateTime.UtcNow;
        DateTime staleBefore = now - StaleOrderAge;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        int released = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.ShowtimeSeats SET HeldByOrderId = NULL, HoldUntilUtc = NULL
            WHERE HeldByOrderId IS NOT NULL AND HoldUntilUtc < {now};
            """, ct);
        int cancelled = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE o SET o.Status = 'Cancelled'
            FROM dbo.Orders AS o
            WHERE o.Status IN ('Draft', 'PendingPayment') AND o.CreatedAtUtc < {staleBefore}
              AND NOT EXISTS (SELECT 1 FROM dbo.Tickets AS t WHERE t.OrderId = o.OrderId AND t.CancelledAtUtc IS NULL)
              AND NOT EXISTS (SELECT 1 FROM dbo.ShowtimeSeats AS s WHERE s.HeldByOrderId = o.OrderId);
            """, ct);
        Audit(actor, "DataCleanup", "Database", DatabaseName, new { ReleasedSeatHolds = released, CancelledStaleOrders = cancelled });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new AdminCleanupResult(released, cancelled);
    }

    // =====================================================================
    // Sao lưu & phục hồi
    // =====================================================================

    public async Task<AdminBackupOverview> BackupsAsync(CancellationToken ct)
    {
        string? directory = await BackupDirectoryAsync(ct);
        var history = await BackupHistoryAsync(null, ct);
        return new AdminBackupOverview(DatabaseName, directory, await DatabaseSizeMbAsync(ct), history);
    }

    /// <summary>Sao lưu toàn bộ CSDL ra file .bak (COPY_ONLY để không ảnh hưởng chuỗi sao lưu khác).</summary>
    public async Task<AdminBackupRow> BackupAsync(int actor, CancellationToken ct)
    {
        bool schemaMatches = await db.Database.SqlQueryRaw<int>("""
            SELECT TRY_CONVERT(int, value) AS [Value] FROM sys.extended_properties
            WHERE class = 0 AND name = N'CinemaSchemaVersion' AND TRY_CONVERT(int, value) IS NOT NULL
            """).AnyAsync(version => version == SchemaVersion, ct);
        if (!schemaMatches)
            throw new BusinessRuleException("backup_schema_mismatch", "Cơ sở dữ liệu chưa ở đúng phiên bản của ứng dụng để tạo bản sao lưu tương thích.");
        string directory = await BackupDirectoryAsync(ct)
            ?? throw new BusinessRuleException("backup_directory_missing",
                "Không xác định được thư mục sao lưu của SQL Server. Hãy khai báo Backup:Directory trong appsettings.");
        string fileName = $"{DatabaseName}_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.bak";
        string path = Path.Combine(directory, fileName);

        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "BACKUP DATABASE @database TO DISK = @path WITH COPY_ONLY, INIT, CHECKSUM, NAME = @name, DESCRIPTION = @description;",
                new object[] { new SqlParameter("@database", DatabaseName), new SqlParameter("@path", path),
                    new SqlParameter("@name", $"STORYLINE {fileName}"), new SqlParameter("@description", BackupDescription) }, ct);
        }
        catch (SqlException ex)
        {
            throw new BusinessRuleException("backup_failed",
                $"SQL Server không sao lưu được vào {directory}. Kiểm tra quyền ghi của dịch vụ SQL Server. Chi tiết: {ex.Message}", 500);
        }

        Audit(actor, "DatabaseBackedUp", "Database", DatabaseName, new { path });
        await db.SaveChangesAsync(ct);
        var latest = await BackupHistoryAsync(null, ct);
        return latest.FirstOrDefault(row => string.Equals(row.FilePath, path, StringComparison.OrdinalIgnoreCase))
               ?? new AdminBackupRow(0, fileName, path, DateTimeOffset.Now, 0, null, File.Exists(path), SchemaCompatible: true);
    }

    /// <summary>
    /// Phục hồi CSDL từ một bản sao lưu trong lịch sử msdb (không nhận đường dẫn tùy ý). Ngắt mọi kết nối đang mở,
    /// ghi đè dữ liệu hiện tại. Cần nhập lại mật khẩu Admin.
    /// </summary>
    public async Task RestoreAsync(int actor, int backupId, AdminReauthInput input, CancellationToken ct)
    {
        await ReauthenticateAsync(actor, input, ct);
        var backup = (await ReadBackupHistoryAsync(backupId, ct)).FirstOrDefault()
                     ?? throw BusinessRuleException.NotFound("backup_not_found", "Không tìm thấy bản sao lưu này.");
        if (!IsCompatible(backup))
            throw new BusinessRuleException("backup_schema_mismatch",
                "Bản sao lưu chưa được xác nhận tương thích với phiên bản này. Phục hồi vào cơ sở dữ liệu riêng và cập nhật lược đồ trước.");
        string databaseName = DatabaseName;
        string connectionString = db.Database.GetConnectionString()
                                  ?? throw new InvalidOperationException("Missing connection string.");
        var builder = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master", Pooling = false };

        await using (var connection = new SqlConnection(builder.ConnectionString))
        {
            await connection.OpenAsync(ct);
            try
            {
                await using (var header = connection.CreateCommand())
                {
                    header.CommandText = "RESTORE HEADERONLY FROM DISK = @path WITH FILE = @position;";
                    header.Parameters.AddWithValue("@path", backup.FilePath);
                    header.Parameters.AddWithValue("@position", backup.Position);
                    await using var reader = await header.ExecuteReaderAsync(ct);
                    if (!await reader.ReadAsync(ct) || reader["BackupSetGUID"] is not Guid setId || setId != backup.SetId ||
                        !Equals(reader["BackupDescription"], BackupDescription) || !Equals(reader["DatabaseName"], databaseName))
                        throw new BusinessRuleException("backup_file_mismatch", "Tệp sao lưu hiện tại không khớp bản đã chọn trong lịch sử.");
                }
                await ExecuteAsync(connection, "RESTORE VERIFYONLY FROM DISK = @path WITH FILE = @position, CHECKSUM;",
                    new SqlParameter("@path", backup.FilePath), new SqlParameter("@position", backup.Position));
            }
            catch (SqlException ex)
            {
                throw new BusinessRuleException("backup_verify_failed", $"Không xác minh được tệp sao lưu. Chi tiết: {ex.Message}");
            }
            ct.ThrowIfCancellationRequested();
            // Once single-user mode is entered, complete the restore or return the database to multi-user mode.
            await ExecuteAsync(connection, $"ALTER DATABASE {Quote(databaseName)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;");
            try
            {
                await ExecuteAsync(connection, "RESTORE DATABASE @database FROM DISK = @path WITH FILE = @position, REPLACE, CHECKSUM;",
                    new SqlParameter("@database", databaseName), new SqlParameter("@path", backup.FilePath),
                    new SqlParameter("@position", backup.Position));
            }
            catch (SqlException ex)
            {
                throw new BusinessRuleException("restore_failed", $"Phục hồi thất bại. Chi tiết: {ex.Message}", 500);
            }
            finally
            {
                await ExecuteAsync(connection, $"ALTER DATABASE {Quote(databaseName)} SET MULTI_USER;");
            }
        }

        // Kết nối cũ trong pool trỏ tới CSDL trước khi phục hồi: bỏ hết để lần truy vấn sau mở kết nối mới.
        SqlConnection.ClearAllPools();
        db.ChangeTracker.Clear();
        try
        {
            Audit(actor, "DatabaseRestored", "Database", databaseName, new { backup.FilePath, backup.FinishedAt });
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException)
        {
            // Bản sao lưu cũ có thể không còn tài khoản Admin hiện tại: phục hồi vẫn thành công, chỉ bỏ dòng nhật ký.
            db.ChangeTracker.Clear();
        }
    }

    /// <summary>Xóa file .bak trên đĩa (chỉ làm được khi web và SQL Server cùng máy). Lịch sử msdb vẫn giữ.</summary>
    public async Task DeleteBackupFileAsync(int actor, int backupId, CancellationToken ct)
    {
        var backup = (await BackupHistoryAsync(backupId, ct)).FirstOrDefault()
                     ?? throw BusinessRuleException.NotFound("backup_not_found", "Không tìm thấy bản sao lưu này.");
        if (!File.Exists(backup.FilePath))
            throw new BusinessRuleException("backup_file_missing",
                "Không thấy file trên máy chủ web (file đã bị xóa hoặc SQL Server nằm ở máy khác).");
        try
        {
            File.Delete(backup.FilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new BusinessRuleException("backup_delete_failed", $"Không xóa được file: {ex.Message}");
        }
        Audit(actor, "BackupFileDeleted", "Database", DatabaseName, new { backup.FilePath });
        await db.SaveChangesAsync(ct);
    }

    // =====================================================================
    // Tiện ích
    // =====================================================================

    private string DatabaseName => db.Database.GetDbConnection().Database;

    private async Task<string?> BackupDirectoryAsync(CancellationToken ct)
    {
        string? configured = configuration["Backup:Directory"];
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.Trim();
        // SQL Server 2019+: thư mục sao lưu mặc định của instance.
        var values = await db.Database.SqlQueryRaw<string>(
                "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(4000)) AS [Value]")
            .ToListAsync(ct);
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }

    private async Task<List<AdminBackupRow>> BackupHistoryAsync(int? backupId, CancellationToken ct)
    {
        var rows = await ReadBackupHistoryAsync(backupId, ct);
        return rows.Select(row => new AdminBackupRow(row.Id, Path.GetFileName(row.FilePath), row.FilePath,
            new DateTimeOffset(row.FinishedAt, TimeZoneInfo.Local.GetUtcOffset(row.FinishedAt)),
            row.SizeMb, row.CreatedBy, File.Exists(row.FilePath), IsCompatible(row))).ToList();
    }

    private static bool IsCompatible(BackupHistoryRow row) => row.Description == BackupDescription && row.SetId.HasValue && row.Position > 0;

    private async Task<List<BackupHistoryRow>> ReadBackupHistoryAsync(int? backupId, CancellationToken ct)
    {
        try
        {
            return await db.Database.SqlQueryRaw<BackupHistoryRow>("""
                SELECT TOP (50) CAST(b.backup_set_id AS int) AS Id, m.physical_device_name AS FilePath,
                       b.backup_finish_date AS FinishedAt, CAST(b.backup_size / 1048576.0 AS decimal(18,2)) AS SizeMb,
                       b.user_name AS CreatedBy, b.description AS Description, b.backup_set_uuid AS SetId,
                       CAST(b.position AS int) AS Position
                FROM msdb.dbo.backupset AS b
                JOIN msdb.dbo.backupmediafamily AS m ON m.media_set_id = b.media_set_id
                WHERE b.database_name = @database AND b.type = 'D' AND m.device_type = 2
                  AND (@id IS NULL OR b.backup_set_id = @id)
                ORDER BY b.backup_finish_date DESC
                """,
                new SqlParameter("@database", DatabaseName),
                new SqlParameter("@id", System.Data.SqlDbType.Int) { Value = (object?)backupId ?? DBNull.Value })
                .ToListAsync(ct);
        }
        catch (SqlException ex)
        {
            throw new BusinessRuleException("backup_history_unavailable",
                $"Không đọc được lịch sử sao lưu trong msdb (tài khoản SQL cần quyền đọc msdb). Chi tiết: {ex.Message}", 500);
        }
    }

    private async Task<decimal> DatabaseSizeMbAsync(CancellationToken ct)
    {
        var values = await db.Database.SqlQueryRaw<decimal>(
                "SELECT CAST(SUM(CAST(size AS bigint)) * 8 / 1024.0 AS decimal(18,2)) AS [Value] FROM sys.database_files")
            .ToListAsync(ct);
        return values.FirstOrDefault();
    }

    private async Task ReauthenticateAsync(int actor, AdminReauthInput? input, CancellationToken ct)
    {
        var account = await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(u => u.UserAccountId == actor, ct)
                      ?? throw BusinessRuleException.NotFound("account_not_found", "Không tìm thấy tài khoản.");
        if (string.IsNullOrEmpty(input?.Password) ||
            hasher.VerifyHashedPassword(account, account.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
            throw BusinessRuleException.Invalid("reauth_failed", "Mật khẩu xác thực lại không đúng.");
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql, params SqlParameter[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 600;
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    private static AdminIntegrityCheck Check(string key, string name, int count, string severity, string description, bool canFix) =>
        new(key, name, count, count == 0 ? "Ok" : severity, description, canFix);

    private void Audit(int actor, string action, string type, string key, object details) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = type, EntityKey = key,
            DetailsJson = JsonSerializer.Serialize(details), OccurredAtUtc = DateTime.UtcNow
        });

    private static string Quote(string name) => "[" + name.Replace("]", "]]") + "]";

    /// <summary>Dòng đọc thô từ msdb (EF SqlQueryRaw cần kiểu có thuộc tính trùng tên cột).</summary>
    internal sealed class BackupHistoryRow
    {
        public int Id { get; set; }
        public string FilePath { get; set; } = "";
        public DateTime FinishedAt { get; set; }
        public decimal SizeMb { get; set; }
        public string? CreatedBy { get; set; }
        public string? Description { get; set; }
        public Guid? SetId { get; set; }
        public int Position { get; set; }
    }
}
