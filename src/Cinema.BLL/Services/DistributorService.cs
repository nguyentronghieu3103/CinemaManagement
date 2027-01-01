using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Nhà phát hành (bảng Distributors); phim liên kết qua tên trong Movies.DistributorName.</summary>
public sealed class DistributorService(CinemaDbContext db)
{
    public async Task<List<ManagerDistributorRow>> ListAsync(CancellationToken ct)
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
            .Select(r => new ManagerDistributorRow(r.Id, r.Name, r.ContactName, r.Phone, r.Email, r.Note, r.Movies,
                r.ApprovedMovies, r.LatestLicenseEnd))
            .ToList();
    }

    public async Task<ManagerDistributorRow> CreateAsync(int actor, ManagerDistributorInput input, CancellationToken ct)
    {
        var value = Validate(input);
        await EnsureNameFreeAsync(value.Name, 0, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.Distributors (Name, ContactName, Phone, Email, Note)
            VALUES ({value.Name}, {value.ContactName}, {value.Phone}, {value.Email}, {value.Note});
            """, ct);
        Audit(actor, "DistributorCreated", value.Name, new { value.Name });
        await db.SaveChangesAsync(ct);
        return (await ListAsync(ct)).First(r => r.Name == value.Name);
    }

    /// <summary>Sửa thông tin; đổi tên thì mọi phim đang dùng tên cũ cũng được đổi theo.</summary>
    public async Task<ManagerDistributorRow> UpdateAsync(int actor, int id, ManagerDistributorInput input, CancellationToken ct)
    {
        var value = Validate(input);
        string oldName = await NameAsync(id, ct);
        await EnsureNameFreeAsync(value.Name, id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.Distributors
            SET Name = {value.Name}, ContactName = {value.ContactName}, Phone = {value.Phone}, Email = {value.Email}, Note = {value.Note}
            WHERE DistributorId = {id};
            """, ct);
        int movies = oldName == value.Name ? 0 : await db.Movies.Where(m => m.DistributorName == oldName)
            .ExecuteUpdateAsync(update => update.SetProperty(m => m.DistributorName, value.Name), ct);
        Audit(actor, "DistributorUpdated", value.Name, new { From = oldName, To = value.Name, Movies = movies });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (await ListAsync(ct)).First(r => r.Id == id);
    }

    /// <summary>Chỉ xóa được nhà phát hành chưa gắn với phim nào.</summary>
    public async Task DeleteAsync(int actor, int id, CancellationToken ct)
    {
        string name = await NameAsync(id, ct);
        int movies = await db.Movies.CountAsync(m => m.DistributorName == name, ct);
        if (movies > 0)
            throw new BusinessRuleException("distributor_in_use",
                $"Nhà phát hành đang gắn với {movies} phim. Hãy đổi nhà phát hành của các phim đó trước khi xóa.");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.Distributors WHERE DistributorId = {id};", ct);
        Audit(actor, "DistributorDeleted", name, new { name });
        await db.SaveChangesAsync(ct);
    }

    private async Task<string> NameAsync(int id, CancellationToken ct) =>
        (await db.Database.SqlQuery<string>($"SELECT Name AS [Value] FROM dbo.Distributors WHERE DistributorId = {id}")
            .ToListAsync(ct)).FirstOrDefault()
        ?? throw BusinessRuleException.NotFound("distributor_not_found", "Không tìm thấy nhà phát hành.");

    private async Task EnsureNameFreeAsync(string name, int ignoreId, CancellationToken ct)
    {
        var ids = await db.Database.SqlQuery<int>(
                $"SELECT DistributorId AS [Value] FROM dbo.Distributors WHERE Name = {name} AND DistributorId <> {ignoreId}")
            .ToListAsync(ct);
        if (ids.Count > 0)
            throw new BusinessRuleException("distributor_exists", $"Nhà phát hành \"{name}\" đã tồn tại.");
    }

    private static ManagerDistributorInput Validate(ManagerDistributorInput? input)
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
        return new ManagerDistributorInput(name, Blank(input.ContactName), phone, email, Blank(input.Note));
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

    private void Audit(int actor, string action, string key, object details) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = "Distributor", EntityKey = key,
            DetailsJson = AuditDetails.Json(details), OccurredAtUtc = DateTime.UtcNow
        });

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int Length(string? value) => value?.Trim().Length ?? 0;
}
