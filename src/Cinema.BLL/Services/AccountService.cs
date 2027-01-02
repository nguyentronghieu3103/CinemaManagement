using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Tài khoản nội bộ (Quản lý, Nhân viên) và tài khoản web của khách: tạo, sửa, khóa, xóa, đặt lại mật khẩu.</summary>
public sealed class AccountService(CinemaDbContext db, IPasswordHasher<UserAccount> hasher)
{
    private static readonly string[] InternalRoles = ["Employee", "Manager"];

    public async Task<ManagerAccountPage> ListAsync(string? search, string? role, bool? active, int page, int size,
        CancellationToken ct)
    {
        page = Math.Clamp(page, 1, 100_000);
        size = Math.Clamp(size, 1, 100);
        var accounts = db.UserAccounts.AsNoTracking();
        if (Blank(search) is { } text)
            accounts = accounts.Where(user => user.LoginName.Contains(text) ||
                (user.RoleCode == "Customer" && user.Member != null ? user.Member.FullName : user.DisplayName).Contains(text) ||
                (user.Email ?? "").Contains(text));
        if (!string.IsNullOrWhiteSpace(role))
            accounts = accounts.Where(user => user.RoleCode == role);
        if (active is not null)
            accounts = accounts.Where(user => user.IsActive == active);

        int total = await accounts.CountAsync(ct);
        var rows = await accounts.OrderBy(user => user.LoginName).Skip((page - 1) * size).Take(size)
            .Select(user => new ManagerAccountRow(user.UserAccountId, user.LoginName,
                user.RoleCode == "Customer" && user.Member != null ? user.Member.FullName : user.DisplayName,
                user.Email, user.Phone, user.EmployeeCode, user.RoleCode, user.IsActive, user.MustChangePassword,
                new DateTimeOffset(user.CreatedAtUtc, TimeSpan.Zero))).ToListAsync(ct);
        return new(rows, total, page, size);
    }

    public async Task<ManagerAccountRow> CreateAsync(int actor, ManagerAccountInput input, CancellationToken ct)
    {
        Validate(input, password: true);
        await EnsureUniqueAsync(input, null, ct);
        var account = new UserAccount
        {
            LoginName = input.LoginName.Trim(), DisplayName = input.DisplayName.Trim(), Email = Blank(input.Email),
            Phone = Blank(input.Phone), EmployeeCode = Blank(input.EmployeeCode) ?? await NextEmployeeCodeAsync(input.Role, ct),
            RoleCode = input.Role, IsActive = true, MustChangePassword = true, CreatedAtUtc = DateTime.UtcNow
        };
        account.PasswordHash = hasher.HashPassword(account, input.InitialPassword!);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.UserAccounts.Add(account);
        await db.SaveChangesAsync(ct); // nhật ký cần mã tài khoản vừa sinh
        Audit(actor, "AccountCreated", account, [], Snapshot(account));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Row(account);
    }

    public async Task<ManagerAccountRow> UpdateAsync(int actor, int id, ManagerAccountInput input, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockManagersAsync(ct);
        var account = await FindAsync(id, ct);
        if (account.RoleCode == "Customer")
            await UpdateCustomerAsync(actor, account, input, ct);
        else
            await UpdateStaffAsync(actor, account, input, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Row(account);
    }

    private async Task UpdateStaffAsync(int actor, UserAccount account, ManagerAccountInput input, CancellationToken ct)
    {
        int id = account.UserAccountId;
        Validate(input, password: false);
        await EnsureUniqueAsync(input, id, ct);
        if (account.RoleCode != input.Role)
        {
            if (actor == id)
                throw BusinessRuleException.Invalid("self_role_change", "Không thể tự đổi vai trò của mình. Nhờ Quản lý khác đổi.");
            if (input.Role != "Manager")
                await EnsureNotLastManagerAsync(account, "Không thể đổi vai trò của Quản lý cuối cùng đang hoạt động.", ct);
            // Cùng khóa với lúc mở ca, để ca không được mở xen giữa lúc kiểm tra và lúc đổi vai trò.
            await PosShiftService.LockEmployeeAsync(db, id, ct);
            if ((await UnfinishedShiftsAsync(id, ct)).FirstOrDefault() is { } shift)
                throw new BusinessRuleException("account_has_open_shift",
                    $"Chưa đổi được vai trò: nhân viên còn ca {shift.Code} ở quầy {shift.Terminal} " +
                    (shift.NeedsRecount ? "đang chờ đếm lại quỹ." : "đang mở.") +
                    " Nhờ nhân viên bàn giao ca, hoặc đóng ca hộ ở mục Ca làm, rồi đổi vai trò.");
        }

        var before = Snapshot(account);
        string? email = Blank(input.Email);
        string loginName = input.LoginName.Trim();
        // Chỉ thay đổi về đăng nhập hoặc quyền mới buộc người đó đăng nhập lại.
        if (!string.Equals(account.LoginName, loginName, StringComparison.OrdinalIgnoreCase) || account.RoleCode != input.Role)
            account.CredentialVersion++;
        if (!string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase))
            account.EmailVerifiedAtUtc = null;
        account.LoginName = loginName;
        account.DisplayName = input.DisplayName.Trim();
        account.Email = email;
        account.Phone = Blank(input.Phone);
        account.EmployeeCode = Blank(input.EmployeeCode) ?? account.EmployeeCode ?? await NextEmployeeCodeAsync(input.Role, ct);
        account.RoleCode = input.Role;
        Audit(actor, "AccountUpdated", account, before, Snapshot(account));
    }

    /// <summary>Sửa họ tên, số điện thoại, email của khách có tài khoản web; hồ sơ hội viên đổi theo.</summary>
    private async Task UpdateCustomerAsync(int actor, UserAccount account, ManagerAccountInput input, CancellationToken ct)
    {
        Validate(input, password: false, customer: true);
        var before = Snapshot(account);
        var member = account.Member;
        // Không đổi tên thì giữ tên trong hồ sơ, vì người khác có thể vừa sửa ở màn hình Thành viên.
        string name = input.DisplayName.Trim();
        if (member is not null && name == input.LoadedDisplayName?.Trim())
            name = member.FullName;
        await CustomerContact.ApplyAsync(db, account, input.Phone, input.Email, ct);
        account.DisplayName = name;
        if (member is not null)
            member.FullName = name;
        Audit(actor, "AccountUpdated", account, before, Snapshot(account));
    }

    /// <summary>
    /// Ca và đơn còn dở của người này, và rạp có còn đủ hai Quản lý nếu thiếu họ không.
    /// Chỉ để cảnh báo, vì có khi cần khóa tài khoản gấp.
    /// </summary>
    public async Task<ManagerAccountWork> WorkAsync(int id, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        return new(await UnfinishedShiftsAsync(id, ct), await db.ShowtimeSeats.AnyAsync(seat =>
            seat.HeldByOrderId != null && seat.HoldUntilUtc > now && seat.Order.CreatedByUserId == id &&
            seat.Order.SalesChannel == "POS" && seat.Order.Status == "Draft", ct) ||
            await db.PendingCounterSales(now).AnyAsync(order => order.CreatedByUserId == id, ct),
            await LeavesOneManagerAsync(id, ct));
    }

    /// <summary>Duyệt hoàn tiền cần một Quản lý khác người tạo khoản, nên rạp nên có ít nhất hai Quản lý.</summary>
    private async Task<bool> LeavesOneManagerAsync(int id, CancellationToken ct)
    {
        var managers = await db.UserAccounts.Where(user => user.RoleCode == "Manager" && user.IsActive)
            .Select(user => user.UserAccountId).ToListAsync(ct);
        return managers.Count == 2 && managers.Contains(id);
    }

    private Task<List<ManagerOpenShift>> UnfinishedShiftsAsync(int employeeId, CancellationToken ct) =>
        db.Shifts.AsNoTracking().Where(shift => shift.EmployeeUserId == employeeId &&
                (shift.Status == "Open" || shift.Status == "Closed" && shift.ReviewNote != null && shift.ReviewNote != ""))
            .OrderByDescending(shift => shift.Status == "Open").ThenBy(shift => shift.ShiftId)
            .Select(shift => new ManagerOpenShift(shift.ShiftCode, shift.TerminalCode, shift.EmployeeUser.DisplayName,
                shift.Status != "Open")).ToListAsync(ct);

    public async Task<ManagerAccountRow> SetActiveAsync(int actor, int id, bool active, CancellationToken ct)
    {
        if (actor == id && !active)
            throw BusinessRuleException.Invalid("self_disable", "Không thể tự khóa tài khoản.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockManagersAsync(ct);
        var account = await FindAsync(id, ct);
        if (!active)
            await EnsureNotLastManagerAsync(account, "Không thể khóa Quản lý cuối cùng đang hoạt động.", ct);
        var before = Snapshot(account);
        account.IsActive = active;
        account.CredentialVersion++;
        Audit(actor, active ? "AccountEnabled" : "AccountDisabled", account, before, Snapshot(account));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Row(account);
    }

    public async Task ResetPasswordAsync(int actor, int id, ManagerPasswordResetInput input, CancellationToken ct)
    {
        ValidatePassword(input.NewPassword);
        var requester = await FindAsync(actor, ct);
        if (hasher.VerifyHashedPassword(requester, requester.PasswordHash, input.CurrentPassword) == PasswordVerificationResult.Failed)
            throw BusinessRuleException.Invalid("reauth_failed", "Mật khẩu xác thực lại không đúng.");
        var account = await FindAsync(id, ct);
        account.PasswordHash = hasher.HashPassword(account, input.NewPassword);
        account.MustChangePassword = input.MustChangePassword;
        account.CredentialVersion++;
        AddLog(actor, "PasswordReset", account, AuditDetails.Json(new { accountId = id }));
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int actor, int id, CancellationToken ct)
    {
        if (actor == id)
            throw BusinessRuleException.Invalid("self_delete", "Không thể tự xóa tài khoản đang đăng nhập.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockManagersAsync(ct);
        var account = await FindAsync(id, ct);
        await EnsureNotLastManagerAsync(account, "Không thể xóa Quản lý cuối cùng đang hoạt động.", ct);
        if (await UsageAsync(id, ct) is { Count: > 0 } usage)
            throw InUse(string.Join(", ", usage));

        // Mã quên mật khẩu chỉ dùng một lần, không phải lịch sử cần giữ nên không cản việc xóa.
        await db.InternalPasswordResetOtps.Where(otp => otp.UserAccountId == id).ExecuteDeleteAsync(ct);
        db.UserAccounts.Remove(account);
        Audit(actor, "AccountDeleted", account, Snapshot(account), []);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            // Người này vừa phát sinh dữ liệu ngay sau lúc kiểm tra.
            throw InUse("đã có dữ liệu trong hệ thống");
        }
        await transaction.CommitAsync(ct);
    }

    private static BusinessRuleException InUse(string usage) => new("account_in_use",
        $"Không xóa được vì người này {usage}, cần giữ lại để tra cứu. Hãy dùng Khóa tài khoản.");

    /// <summary>Những việc tài khoản đã làm mà lịch sử của rạp còn trỏ tới.</summary>
    private async Task<List<string>> UsageAsync(int id, CancellationToken ct)
    {
        List<string> usage = [];
        if (await db.Showtimes.AnyAsync(showtime => showtime.CreatedByUserId == id, ct))
            usage.Add("đã tạo suất chiếu");
        if (await db.TicketScanLogs.AnyAsync(scan => scan.EmployeeUserId == id, ct) ||
            await db.Tickets.AnyAsync(ticket => ticket.CheckedInByUserId == id, ct))
            usage.Add("đã soát vé");
        if (await db.PointTransactions.AnyAsync(entry => entry.CreatedByUserId == id, ct))
            usage.Add("đã có giao dịch điểm");
        if (await db.Orders.AnyAsync(order => order.CreatedByUserId == id, ct))
            usage.Add("đã lập đơn hàng");
        if (await db.Shifts.AnyAsync(shift => shift.EmployeeUserId == id || shift.ReviewedByUserId == id, ct))
            usage.Add("đã mở hoặc duyệt ca");
        if (await db.RefundRequests.AnyAsync(refund => refund.RequestedByUserId == id || refund.ApprovedOrRejectedByUserId == id ||
                refund.ProcessedByUserId == id || refund.DisruptedByUserId == id, ct))
            usage.Add("đã xử lý hoàn tiền");
        if (await db.StockMovements.AnyAsync(movement => movement.CreatedByUserId == id, ct))
            usage.Add("đã nhập xuất kho");
        if (await db.Members.AnyAsync(member => member.UserAccountId == id, ct))
            usage.Add("có hồ sơ hội viên");
        if (usage.Count == 0 && (await db.AuditLogs.AnyAsync(log => log.ActorUserId == id, ct) ||
                await db.Movies.AnyAsync(movie => movie.ApprovedByUserId == id, ct) ||
                await db.RolePermissions.AnyAsync(permission => permission.UpdatedByUserId == id, ct)))
            usage.Add("đã có thao tác trong nhật ký");
        return usage;
    }

    /// <summary>Hai Quản lý khóa hoặc hạ quyền lẫn nhau cùng lúc thì người sau phải thấy thay đổi của người trước.</summary>
    private Task LockManagersAsync(CancellationToken ct) =>
        PosSeatHoldService.LockResourceAsync(db, "Cinema.ActiveManagers", ct);

    /// <summary>Rạp luôn phải còn ít nhất một Quản lý đang hoạt động. Gọi sau LockManagersAsync.</summary>
    private async Task EnsureNotLastManagerAsync(UserAccount account, string message, CancellationToken ct)
    {
        if (account is { RoleCode: "Manager", IsActive: true } && !await db.UserAccounts.AnyAsync(user =>
                user.UserAccountId != account.UserAccountId && user.RoleCode == "Manager" && user.IsActive, ct))
            throw BusinessRuleException.Invalid("last_manager", message);
    }

    private async Task<UserAccount> FindAsync(int id, CancellationToken ct) =>
        await db.UserAccounts.Include(user => user.Member).SingleOrDefaultAsync(user => user.UserAccountId == id, ct)
        ?? throw BusinessRuleException.NotFound("account_not_found", "Không tìm thấy tài khoản.");

    private async Task EnsureUniqueAsync(ManagerAccountInput input, int? ignoredId, CancellationToken ct)
    {
        string login = input.LoginName.Trim();
        string? email = Blank(input.Email), phone = Blank(input.Phone), code = Blank(input.EmployeeCode);
        if (await db.UserAccounts.AnyAsync(user => user.UserAccountId != ignoredId &&
                (user.LoginName == login || (email != null && user.Email == email) ||
                 (phone != null && user.Phone == phone) || (code != null && user.EmployeeCode == code)), ct))
            throw BusinessRuleException.Invalid("account_duplicate",
                "Tên đăng nhập, email, số điện thoại hoặc mã nhân viên đã tồn tại.");
    }

    private async Task<string> NextEmployeeCodeAsync(string role, CancellationToken ct)
    {
        string prefix = role == "Manager" ? "QL" : "NV";
        var codes = await db.UserAccounts.AsNoTracking()
            .Where(user => user.EmployeeCode != null && user.EmployeeCode.StartsWith(prefix))
            .Select(user => user.EmployeeCode).ToListAsync(ct);
        int next = codes.Select(code => int.TryParse(code.Substring(prefix.Length), out int number) ? number : 0)
            .DefaultIfEmpty(0).Max() + 1;
        return $"{prefix}{next:0000}";
    }

    private static void Validate(ManagerAccountInput input, bool password, bool customer = false)
    {
        if (!customer && string.IsNullOrWhiteSpace(input.Email))
            throw BusinessRuleException.Invalid("invalid_email", "Vui lòng nhập email.");
        if (Blank(input.Email) is { } email && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw BusinessRuleException.Invalid("invalid_email", "Email không đúng định dạng (ví dụ: ten@domain.vn).");
        if (Blank(input.Phone) is { } phone && !Regex.IsMatch(phone, "^0[0-9]{9}$"))
            throw BusinessRuleException.Invalid("invalid_phone", "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
        if (string.IsNullOrWhiteSpace(input.LoginName) || string.IsNullOrWhiteSpace(input.DisplayName) ||
            (password && string.IsNullOrWhiteSpace(input.InitialPassword)))
            throw BusinessRuleException.Invalid("invalid_account", "Thiếu thông tin tài khoản bắt buộc.");
        if (!customer && !InternalLoginNameRules.IsValid(input.LoginName))
            throw BusinessRuleException.Invalid("invalid_login", InternalLoginNameRules.ErrorMessage);
        if (input.DisplayName.Trim().Length is < 2 or > 120)
            throw BusinessRuleException.Invalid("invalid_display_name", "Họ tên phải từ 2 đến 120 ký tự.");
        if (input.Email?.Trim().Length > 254)
            throw BusinessRuleException.Invalid("invalid_email", "Email tối đa 254 ký tự.");
        if (password)
            ValidatePassword(input.InitialPassword);
        if (!customer && !InternalRoles.Contains(input.Role))
            throw BusinessRuleException.Invalid("invalid_role", "Vai trò không hợp lệ.");
    }

    private static void ValidatePassword(string? password)
    {
        if (!InternalPasswordRules.IsValid(password))
            throw BusinessRuleException.Invalid("weak_password", InternalPasswordRules.ErrorMessage);
    }

    private static (string, object?)[] Snapshot(UserAccount account) =>
    [
        ("Tên đăng nhập", account.LoginName),
        ("Họ tên", account is { RoleCode: "Customer", Member: { } member } ? member.FullName : account.DisplayName),
        ("Email", account.Email), ("Số điện thoại", account.Phone), ("Mã nhân viên", account.EmployeeCode),
        ("Vai trò", account.RoleCode switch { "Manager" => "Quản lý", "Employee" => "Nhân viên", "Customer" => "Khách hàng", var role => role }),
        ("Trạng thái", account.IsActive ? "Đang hoạt động" : "Đã khóa")
    ];

    private void Audit(int actor, string action, UserAccount account, (string, object?)[] before, (string, object?)[] after) =>
        AddLog(actor, action, account, AuditDetails.Json(new
        {
            accountId = account.UserAccountId, changes = AuditDetails.Diff(before, after)
        }));

    private void AddLog(int actor, string action, UserAccount account, string? details) => db.AuditLogs.Add(new AuditLog
    {
        ActorUserId = actor, OccurredAtUtc = DateTime.UtcNow, ActionCode = action, EntityType = "UserAccount",
        EntityKey = account.LoginName, DetailsJson = details
    });

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ManagerAccountRow Row(UserAccount x) =>
        new(x.UserAccountId, x.LoginName, x is { RoleCode: "Customer", Member: { } member } ? member.FullName : x.DisplayName,
            x.Email, x.Phone, x.EmployeeCode, x.RoleCode, x.IsActive, x.MustChangePassword, new DateTimeOffset(x.CreatedAtUtc, TimeSpan.Zero));
}
