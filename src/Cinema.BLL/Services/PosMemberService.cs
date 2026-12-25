using System.Net.Mail;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class PosMemberService(CinemaDbContext db)
{
    internal const string InactiveMessage = "Hồ sơ thành viên đang ngừng. Nhờ Quản lý mở lại.";

    public async Task<PosMemberPage> ListAsync(string? search, string? tier, bool? active, int page, int size,
        CancellationToken ct)
    {
        var query = db.Members.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string key = search.Trim();
            query = query.Where(member => member.Phone.Contains(key) || member.FullName.Contains(key) ||
                member.MemberCode.Contains(key));
        }
        if (tier is "Silver" or "Gold" or "Diamond")
            query = query.Where(member => member.TierCode == tier);
        if (active is bool isActive)
            query = query.Where(member => member.IsActive == isActive);

        size = size is 8 or 16 or 24 ? size : 8;
        int total = await query.CountAsync(ct);
        (page, int pages) = PageBounds(page, total, size);
        var members = await query.OrderByDescending(member => member.MemberId)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(page, pages, total, members.Select(ToProfile).ToArray());
    }

    public async Task<PosMemberProfile?> GetAsync(int id, CancellationToken ct)
    {
        var member = await db.Members.AsNoTracking().SingleOrDefaultAsync(member => member.MemberId == id, ct);
        return member is null ? null : ToProfile(member);
    }

    public async Task<PosMemberProfile> RegisterAsync(int actor, PosMemberRegistration input, CancellationToken ct)
    {
        string name = ValidateName(input.FullName);
        var (phone, email) = ValidateContact(input.Phone, input.Email);
        if (input.BirthDate > DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset).DateTime))
            throw new PosMemberException("invalid_member", "Ngày sinh phải từ hôm nay trở về trước.");
        if (input.Gender is not null and not ("Male" or "Female" or "Other"))
            throw new PosMemberException("invalid_member", "Giới tính không hợp lệ.");
        if (!input.AcceptedTerms)
            throw new PosMemberException("invalid_member", "Khách cần đồng ý điều khoản thành viên.");
        var existing = await db.Members.AsNoTracking()
            .Where(member => member.Phone == phone || (email != null && member.Email == email))
            .Select(member => new { member.IsActive }).ToListAsync(ct);
        if (existing.Count > 0)
            throw new PosMemberException("duplicate_member", existing.Any(member => !member.IsActive)
                ? "Số điện thoại hoặc email thuộc một hồ sơ đang ngừng. Nhờ Quản lý mở lại, không cần đăng ký mới."
                : "Số điện thoại hoặc email đã có hồ sơ. Hãy tra cứu thành viên.");

        var now = DateTime.UtcNow;
        var member = new Member
        {
            MemberCode = $"MEM-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            FullName = name, Phone = phone, Email = email, BirthDate = input.BirthDate, GenderCode = input.Gender,
            TermsVersion = "1", TermsAcceptedAtUtc = now, JoinedAtUtc = now, TierCode = "Silver", IsActive = true
        };
        // Hồ sơ và điểm chào mừng phải cùng được lưu; số dư do trigger của sổ điểm cập nhật.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Members.Add(member);
        await db.SaveChangesAsync(ct);
        db.PointTransactions.Add(new PointTransaction
        {
            MemberId = member.MemberId, EntryType = "Adjust",
            TierPointsDelta = PosMemberPolicy.WelcomePoints, SpendablePointsDelta = PosMemberPolicy.WelcomePoints,
            Note = "Điểm chào mừng hội viên mới đăng ký tại quầy", CreatedByUserId = actor, CreatedAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await db.Entry(member).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
        return ToProfile(member);
    }

    public async Task<PosMemberProfile?> EditAsync(int id, int actor, PosMemberEdit input, CancellationToken ct)
    {
        string name = ValidateName(input.FullName);
        if (!CustomerAuthService.IsBirthDateValid(input.BirthDate))
            throw new PosMemberException("invalid_member", "Ngày sinh không hợp lệ.");
        ValidateGender(input.Gender);
        var member = await db.Members.SingleOrDefaultAsync(member => member.MemberId == id, ct);
        if (member is null)
            return null;
        member.FullName = name;
        if (ApplyBirthDate(member, input.BirthDate, input.ClearBirthDate))
            AuditEdit("MemberBirthDateUpdated");
        if (ApplyGender(member, input.Gender))
            AuditEdit("MemberGenderUpdated");
        await db.SaveChangesAsync(ct);
        return ToProfile(member);

        void AuditEdit(string action) => db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = "Member",
            EntityKey = id.ToString(), OccurredAtUtc = DateTime.UtcNow
        });
    }

    internal static void ValidateGender(string? gender)
    {
        if (gender is not (null or "" or "Male" or "Female" or "Other"))
            throw new PosMemberException("invalid_member", "Giới tính không hợp lệ.");
    }

    /// <summary>Trả về true khi ngày sinh thực sự thay đổi. Không có ngày mới và không có cờ xóa thì giữ nguyên.</summary>
    internal static bool ApplyBirthDate(Member member, DateOnly? birthDate, bool clear)
    {
        DateOnly? next = birthDate ?? (clear ? null : member.BirthDate);
        if (next == member.BirthDate)
            return false;
        member.BirthDate = next;
        return true;
    }

    /// <summary>Trả về true khi giới tính thực sự thay đổi. null = giữ nguyên, chuỗi rỗng = xóa.</summary>
    internal static bool ApplyGender(Member member, string? gender)
    {
        string? next = gender is null ? member.GenderCode : gender.Length == 0 ? null : gender;
        if (next == member.GenderCode)
            return false;
        member.GenderCode = next;
        return true;
    }

    public async Task<PosMemberActivityPage> ActivityAsync(int id, bool purchases, int page, CancellationToken ct)
    {
        int size = purchases ? 3 : 4;
        int total;
        int pages;
        PosMemberActivity[] entries;
        if (purchases)
        {
            var orders = db.Orders.AsNoTracking().Where(order => order.MemberId == id && !order.PaymentNeedsReview &&
                (order.Status == "Paid" || order.Status == "Refunded") && order.PaidAtUtc != null);
            total = await orders.CountAsync(ct);
            (page, pages) = PageBounds(page, total, size);
            var list = await orders.OrderByDescending(order => order.PaidAtUtc).ThenByDescending(order => order.OrderId)
                .Skip((page - 1) * size).Take(size)
                .Select(order => new { order.PaidAtUtc, order.OrderCode, order.Status, order.TotalAmount }).ToListAsync(ct);
            entries = list.Select(order => new PosMemberActivity(Local(order.PaidAtUtc!.Value), order.OrderCode,
                order.Status, order.TotalAmount)).ToArray();
        }
        else
        {
            var ledger = db.PointTransactions.AsNoTracking().Where(item => item.MemberId == id);
            total = await ledger.CountAsync(ct);
            (page, pages) = PageBounds(page, total, size);
            var list = await ledger.OrderByDescending(item => item.PointTransactionId)
                .Skip((page - 1) * size).Take(size)
                .Select(item => new
                {
                    item.CreatedAtUtc, item.Order.OrderCode, item.EntryType, item.Order.TotalAmount,
                    item.TierPointsDelta, item.SpendablePointsDelta
                }).ToListAsync(ct);
            entries = list.Select(item => new PosMemberActivity(Local(item.CreatedAtUtc), item.OrderCode,
                item.EntryType, item.TotalAmount, item.TierPointsDelta, item.SpendablePointsDelta)).ToArray();
        }
        return new(page, pages, total, entries);
    }

    private static (int Page, int Pages) PageBounds(int requested, int total, int size)
    {
        int pages = Math.Max(1, (int)Math.Ceiling((double)total / size));
        return (Math.Clamp(requested, 1, pages), pages);
    }

    internal static (string Phone, string? Email) ValidateContact(string? rawPhone, string? rawEmail)
    {
        string phone = (rawPhone ?? string.Empty).Replace(" ", "", StringComparison.Ordinal).Trim();
        string? email = string.IsNullOrWhiteSpace(rawEmail) ? null : rawEmail.Trim();
        if (phone.Length != 10 || phone[0] != '0' || !phone.All(char.IsAsciiDigit))
            throw new PosMemberException("invalid_member", "Nhập số điện thoại 10 chữ số, bắt đầu bằng 0.");
        if (email is not null && (email.Length > 254 || !MailAddress.TryCreate(email, out var address) ||
                !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase)))
            throw new PosMemberException("invalid_member", "Email nhận vé không hợp lệ.");
        return (phone, email);
    }

    internal static string ValidateName(string? value)
    {
        string name = value?.Trim() ?? string.Empty;
        return name.Length is >= 1 and <= 120 ? name :
            throw new PosMemberException("invalid_member", "Nhập họ tên từ 1 đến 120 ký tự.");
    }

    private static DateTimeOffset Local(DateTime utc) => new DateTimeOffset(utc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);

    private static PosMemberProfile ToProfile(Member member) => new(member.MemberId, member.MemberCode,
        member.FullName, member.Phone, member.Email, member.BirthDate, member.GenderCode, member.TierCode,
        Math.Max(0, member.TierPoints), Math.Max(0, member.SpendablePoints), member.IsActive, Local(member.JoinedAtUtc));
}

public sealed class PosMemberException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
