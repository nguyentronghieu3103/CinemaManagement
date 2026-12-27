using Cinema.DAL.Data;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Danh mục ca làm mẫu và quầy bán (bảng ShiftTemplates, PosTerminals) do Quản lý cấu hình.</summary>
public sealed class ShiftOptionsService(CinemaDbContext db)
{
    public async Task<PosShiftOptions> OptionsAsync(bool includeInactive, CancellationToken ct)
    {
        var templates = await db.Database.SqlQueryRaw<TemplateRow>(
                "SELECT ShiftTemplateId AS Id, Label, StartLocal, EndLocal, IsActive FROM dbo.ShiftTemplates")
            .ToListAsync(ct);
        var terminals = await db.Database.SqlQueryRaw<TerminalRow>(
                "SELECT PosTerminalId AS Id, TerminalCode AS Code, TerminalName AS Name, IsActive FROM dbo.PosTerminals")
            .ToListAsync(ct);
        return new PosShiftOptions(
            templates.Where(t => includeInactive || t.IsActive).OrderBy(t => t.StartLocal)
                .Select(t => new PosShiftTemplate(t.Id, t.Label, TimeOnly.FromTimeSpan(t.StartLocal), TimeOnly.FromTimeSpan(t.EndLocal), t.IsActive))
                .ToList(),
            terminals.Where(t => includeInactive || t.IsActive).OrderBy(t => t.Code)
                .Select(t => new PosTerminal(t.Id, t.Code, t.Name, t.IsActive))
                .ToList(), templates.Count > 0, terminals.Count > 0);
    }

    /// <summary>Ghi đè toàn bộ danh mục: dòng Id = 0 thêm mới, dòng có Id thì sửa, dòng không còn trong danh sách thì xóa.</summary>
    public async Task<PosShiftOptions> SaveAsync(PosShiftOptions input, CancellationToken ct)
    {
        var templates = (input?.Templates ?? []).Select(t => t with { Label = t.Label?.Trim() ?? "" }).ToList();
        var terminals = (input?.Terminals ?? [])
            .Select(t => t with { Code = t.Code?.Trim().ToUpperInvariant() ?? "", Name = t.Name?.Trim() ?? "" }).ToList();

        foreach (var t in templates)
        {
            if (t.Label.Length is 0 or > 50)
                throw new PosPaymentException("invalid_shift", "Tên ca không được trống và tối đa 50 ký tự.");
            if (t.StartLocal == t.EndLocal)
                throw new PosPaymentException("invalid_shift", $"Ca \"{t.Label}\": giờ bắt đầu và kết thúc phải khác nhau.");
        }
        if (templates.GroupBy(t => t.Label, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
            throw new PosPaymentException("invalid_shift", "Tên ca bị trùng.");
        foreach (var t in terminals)
        {
            if (!PosShiftRules.IsValidTerminalCode(t.Code))
                throw new PosPaymentException("invalid_shift", PosShiftRules.TerminalCodeError);
            if (t.Name.Length is 0 or > 80)
                throw new PosPaymentException("invalid_shift", $"Quầy {t.Code}: tên quầy không được trống và tối đa 80 ký tự.");
        }
        if (terminals.GroupBy(t => t.Code).Any(g => g.Count() > 1))
            throw new PosPaymentException("invalid_shift", "Mã quầy bị trùng.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.ShiftOptions", ct);
        string keepTemplates = string.Join(",", templates.Where(t => t.Id > 0).Select(t => t.Id).Append(0));
        string keepTerminals = string.Join(",", terminals.Where(t => t.Id > 0).Select(t => t.Id).Append(0));
        // Danh sách Id chỉ gồm số nguyên do server tạo nên ghép trực tiếp được.
#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync($"DELETE dbo.ShiftTemplates WHERE ShiftTemplateId NOT IN ({keepTemplates});", ct);
        await db.Database.ExecuteSqlRawAsync($"DELETE dbo.PosTerminals WHERE PosTerminalId NOT IN ({keepTerminals});", ct);
#pragma warning restore EF1002
        // Đổi sang tên tạm trước, để đổi chéo tên hai ca hoặc mã hai quầy không vướng ràng buộc trùng giữa chừng.
        await db.Database.ExecuteSqlRawAsync("UPDATE dbo.ShiftTemplates SET Label = CONVERT(nvarchar(36), NEWID());", ct);
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE dbo.PosTerminals SET TerminalCode = LEFT(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), 24);", ct);
        foreach (var t in templates)
        {
            TimeSpan start = t.StartLocal.ToTimeSpan(), end = t.EndLocal.ToTimeSpan();
            if (t.Id > 0)
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE dbo.ShiftTemplates SET Label = {t.Label}, StartLocal = {start}, EndLocal = {end}, IsActive = {t.IsActive}
                    WHERE ShiftTemplateId = {t.Id};
                    """, ct);
            else
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.ShiftTemplates (Label, StartLocal, EndLocal, IsActive) VALUES ({t.Label}, {start}, {end}, {t.IsActive});
                    """, ct);
        }
        foreach (var t in terminals)
        {
            if (t.Id > 0)
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE dbo.PosTerminals SET TerminalCode = {t.Code}, TerminalName = {t.Name}, IsActive = {t.IsActive}
                    WHERE PosTerminalId = {t.Id};
                    """, ct);
            else
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.PosTerminals (TerminalCode, TerminalName, IsActive) VALUES ({t.Code}, {t.Name}, {t.IsActive});
                    """, ct);
        }
        await transaction.CommitAsync(ct);
        return await OptionsAsync(true, ct);
    }

    /// <summary>Kiểm tra quầy/ca nhân viên chọn khi mở ca. Trả về giờ ca mẫu (nếu có) để lưu vào ca.</summary>
    internal async Task<(TimeOnly? Start, TimeOnly? End)> ValidateOpeningAsync(string terminal, string label, CancellationToken ct)
    {
        var options = await OptionsAsync(false, ct);
        if (options.TerminalsConfigured && options.Terminals.All(t => t.Code != terminal))
            throw new PosPaymentException("invalid_shift", "Quầy này không có trong danh sách quầy Quản lý đã tạo.");
        var template = options.Templates.FirstOrDefault(t => string.Equals(t.Label, label, StringComparison.OrdinalIgnoreCase));
        if (options.TemplatesConfigured && template is null)
            throw new PosPaymentException("invalid_shift", "Ca này không có trong danh sách ca Quản lý đã tạo.");
        return (template?.StartLocal, template?.EndLocal);
    }

    internal sealed class TemplateRow
    {
        public int Id { get; set; }
        public string Label { get; set; } = "";
        public TimeSpan StartLocal { get; set; }
        public TimeSpan EndLocal { get; set; }
        public bool IsActive { get; set; }
    }

    internal sealed class TerminalRow
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsActive { get; set; }
    }
}
