using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class AdminConsoleService(CinemaDbContext db, IPasswordHasher<UserAccount> hasher)
{
    private static readonly string[] Roles = ["Employee", "Manager", "Admin"];
    public async Task<AdminAccountPage> AccountsAsync(string? search, string? role, bool? active, int page, int size, CancellationToken ct)
    { page = Math.Clamp(page,1,100000); size = Math.Clamp(size,1,100); var q=db.UserAccounts.AsNoTracking();
      if (!string.IsNullOrWhiteSpace(search)) { var s=search.Trim(); q=q.Where(x=>x.LoginName.Contains(s)||(x.RoleCode=="Customer"&&x.Member!=null?x.Member.FullName:x.DisplayName).Contains(s)||(x.Email??"").Contains(s)); }
      if (!string.IsNullOrWhiteSpace(role)) q=q.Where(x=>x.RoleCode==role); if(active is not null) q=q.Where(x=>x.IsActive==active);
      var total=await q.CountAsync(ct); var rows=await q.OrderBy(x=>x.LoginName).Skip((page-1)*size).Take(size).Select(x=>new AdminAccountRow(x.UserAccountId,x.LoginName,x.RoleCode=="Customer"&&x.Member!=null?x.Member.FullName:x.DisplayName,x.Email,x.Phone,x.EmployeeCode,x.RoleCode,x.IsActive,x.MustChangePassword,new DateTimeOffset(x.CreatedAtUtc,TimeSpan.Zero))).ToListAsync(ct); return new(rows,total,page,size); }
    public async Task<AdminAccountRow> CreateAsync(int actor, AdminAccountInput i, CancellationToken ct)
    { Validate(i); await EnsureUniqueAsync(i, null, ct);
      var a=new UserAccount { LoginName=i.LoginName.Trim(),DisplayName=i.DisplayName.Trim(),Email=Blank(i.Email),Phone=Blank(i.Phone),EmployeeCode=Blank(i.EmployeeCode)??await NextEmployeeCodeAsync(i.Role,ct),RoleCode=i.Role,IsActive=true,MustChangePassword=true,CreatedAtUtc=DateTime.UtcNow }; a.PasswordHash=hasher.HashPassword(a,i.InitialPassword!); db.UserAccounts.Add(a); await Audit(actor,"AccountCreated","UserAccount",a.LoginName,Changes([],Snapshot(a)),ct); await db.SaveChangesAsync(ct); return Row(a); }
    public async Task<AdminAccountRow> UpdateAsync(int actor, int id, AdminAccountInput input, CancellationToken ct)
    {
        var account = await Account(id, ct);
        if (account.RoleCode == "Customer")
            return await UpdateCustomerAsync(actor, account, input, ct);
        Validate(input, false);
        await EnsureUniqueAsync(input, id, ct);
        if (input.Role != "Admin")
            await EnsureNotLastAdminAsync(account, "Không thể hạ quyền Admin cuối cùng.", ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (account.RoleCode != input.Role)
        {
            // Cùng khóa với lúc mở ca, để ca không được mở xen giữa lúc kiểm tra và lúc đổi vai trò.
            await PosShiftService.LockEmployeeAsync(db, id, ct);
            if ((await UnfinishedShiftsAsync(id, ct)).FirstOrDefault() is { } shift)
                throw new BusinessRuleException("account_has_open_shift",
                    $"Chưa đổi được vai trò: nhân viên còn ca {shift.Code} ở quầy {shift.Terminal} " +
                    (shift.NeedsRecount ? "đang chờ đếm lại quỹ." : "đang mở.") +
                    " Nhờ nhân viên bàn giao ca, hoặc đóng ca hộ ở mục Duyệt ca, rồi đổi vai trò.");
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
        await Audit(actor, "AccountUpdated", "UserAccount", account.LoginName, Changes(before, Snapshot(account)), ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Row(account);
    }

    /// <summary>Ca và đơn còn dở của một nhân viên. Chỉ để cảnh báo, vì có khi cần khóa tài khoản gấp.</summary>
    public async Task<AdminAccountWork> WorkAsync(int id, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        return new(await UnfinishedShiftsAsync(id, ct), await db.ShowtimeSeats.AnyAsync(seat =>
            seat.HeldByOrderId != null && seat.HoldUntilUtc > now && seat.Order.CreatedByUserId == id &&
            seat.Order.SalesChannel == "POS" && seat.Order.Status == "Draft", ct) ||
            await db.PendingCounterSales(now).AnyAsync(order => order.CreatedByUserId == id, ct));
    }

    private Task<List<AdminOpenShift>> UnfinishedShiftsAsync(int employeeId, CancellationToken ct) =>
        db.Shifts.AsNoTracking().Where(shift => shift.EmployeeUserId == employeeId &&
                (shift.Status == "Open" || shift.Status == "Closed" && shift.ReviewNote != null && shift.ReviewNote != ""))
            .OrderByDescending(shift => shift.Status == "Open").ThenBy(shift => shift.ShiftId)
            .Select(shift => new AdminOpenShift(shift.ShiftCode, shift.TerminalCode, shift.EmployeeUser.DisplayName,
                shift.Status != "Open")).ToListAsync(ct);

    /// <summary>
    /// Admin sửa họ tên, số điện thoại, email của khách có tài khoản web; hồ sơ hội viên đổi theo.
    /// Khách đăng nhập bằng số cũ thì tên đăng nhập đổi sang số mới. Tên đăng nhập là email thuộc tài khoản
    /// Google/Facebook, phải giữ nguyên để lần sau vẫn vào đúng hồ sơ; khách vẫn đăng nhập được bằng email mới.
    /// </summary>
    private async Task<AdminAccountRow> UpdateCustomerAsync(int actor, UserAccount account, AdminAccountInput input, CancellationToken ct)
    {
        Validate(input, false, true);
        var member = account.Member;
        string? phone = Blank(input.Phone);
        string? email = Blank(input.Email)?.ToLowerInvariant();
        bool phoneChanged = phone != account.Phone;
        bool emailChanged = !string.Equals(email, account.Email, StringComparison.OrdinalIgnoreCase);
        if (phone is null && (account.Phone ?? member?.Phone) is not null)
            throw BusinessRuleException.Invalid("invalid_phone", CustomerPhoneRules.MissingNumberMessage);
        if (phoneChanged && !CustomerPhoneRules.IsValid(phone))
            throw BusinessRuleException.Invalid("invalid_phone", CustomerPhoneRules.InvalidNumberMessage);
        if (email is null && account.Email is not null)
            throw BusinessRuleException.Invalid("invalid_email", "Không được để trống email, vì khách cần email để lấy lại mật khẩu.");
        if (emailChanged && !CustomerAuthService.IsEmailValid(email))
            throw BusinessRuleException.Invalid("invalid_email", "Email không đúng định dạng (ví dụ: ten@domain.vn).");

        if (await db.UserAccounts.AnyAsync(a => a.UserAccountId != account.UserAccountId &&
                ((phone != null && (a.Phone == phone || a.LoginName == phone)) ||
                 (email != null && (a.Email == email || a.LoginName == email))), ct))
            throw BusinessRuleException.Invalid("account_duplicate", "Số điện thoại hoặc email đã thuộc tài khoản khác.");
        if (member is not null && await db.Members.AnyAsync(m => m.MemberId != member.MemberId &&
                ((email != null && m.Email == email) || (phone != null && m.Phone == phone)), ct))
            throw BusinessRuleException.Invalid("member_contact_duplicate", "Email hoặc số điện thoại đã thuộc hồ sơ hội viên khác.");

        string loginName = account.LoginName == account.Phone ? phone! : account.LoginName;
        if (account.LoginName != loginName || (emailChanged && account.LoginName.Contains('@')))
            account.CredentialVersion++;
        if (emailChanged)
            account.EmailVerifiedAtUtc = null;
        // Admin không đổi tên thì giữ tên trong hồ sơ, vì Quản lý có thể vừa sửa sau khi Admin mở màn hình.
        string name = input.DisplayName.Trim();
        if (member is not null && name == input.LoadedDisplayName?.Trim())
            name = member.FullName;

        var before = Snapshot(account);
        account.LoginName = loginName;
        account.DisplayName = name;
        account.Phone = phone;
        account.Email = email;
        if (member is not null)
        {
            member.FullName = name;
            member.Phone = phone ?? member.Phone;
            member.Email = email;
        }
        await Audit(actor, "AccountUpdated", "UserAccount", account.LoginName, Changes(before, Snapshot(account)), ct);
        await db.SaveChangesAsync(ct);
        return Row(account);
    }
    public async Task DeleteAccountAsync(int actor, int id, CancellationToken ct)
    {
        if (actor == id)
            throw BusinessRuleException.Invalid("self_delete", "Không thể tự xóa tài khoản đang đăng nhập.");
        var account = await Account(id, ct);
        await EnsureNotLastAdminAsync(account, "Không thể xóa Admin cuối cùng.", ct);
        if (await AccountUsageAsync(id, ct) is { Count: > 0 } usage)
            throw AccountInUse(string.Join(", ", usage));

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Mã quên mật khẩu chỉ dùng một lần, không phải lịch sử cần giữ nên không cản việc xóa.
        await db.InternalPasswordResetOtps.Where(otp => otp.UserAccountId == id).ExecuteDeleteAsync(ct);
        db.UserAccounts.Remove(account);
        await Audit(actor, "AccountDeleted", "UserAccount", account.LoginName, Changes(Snapshot(account), []), ct);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            // Người này vừa phát sinh dữ liệu ngay sau lúc kiểm tra.
            throw AccountInUse("đã có dữ liệu trong hệ thống");
        }
        await transaction.CommitAsync(ct);
    }

    private static BusinessRuleException AccountInUse(string usage) => new("account_in_use",
        $"Không xóa được vì người này {usage}, cần giữ lại để tra cứu. Hãy dùng Khóa tài khoản.");

    /// <summary>Những việc tài khoản đã làm mà lịch sử của rạp còn trỏ tới.</summary>
    private async Task<List<string>> AccountUsageAsync(int id, CancellationToken ct)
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

    /// <summary>Chỉ chặn khi tài khoản này là Admin đang hoạt động cuối cùng; Admin đã khóa thì cho qua.</summary>
    private async Task EnsureNotLastAdminAsync(UserAccount account, string message, CancellationToken ct)
    {
        if (account is { RoleCode: "Admin", IsActive: true } &&
            await db.UserAccounts.CountAsync(user => user.RoleCode == "Admin" && user.IsActive, ct) <= 1)
            throw BusinessRuleException.Invalid("last_admin", message);
    }

    public async Task<AdminAccountRow> StatusAsync(int actor, int id, bool active, CancellationToken ct)
    {
        if (actor == id && !active)
            throw BusinessRuleException.Invalid("self_disable", "Không thể tự khóa tài khoản.");
        var account = await Account(id, ct);
        if (!active)
            await EnsureNotLastAdminAsync(account, "Không thể khóa Admin cuối cùng.", ct);
        var before = Snapshot(account);
        account.IsActive = active;
        account.CredentialVersion++;
        await Audit(actor, active ? "AccountEnabled" : "AccountDisabled", "UserAccount", account.LoginName,
            Changes(before, Snapshot(account)), ct);
        await db.SaveChangesAsync(ct);
        return Row(account);
    }

    public async Task ResetPasswordAsync(int actor,int id,AdminPasswordResetInput i,CancellationToken ct)
    { ValidatePassword(i.NewPassword); var requester=await Account(actor,ct);if(hasher.VerifyHashedPassword(requester,requester.PasswordHash,i.CurrentPassword)==PasswordVerificationResult.Failed)throw BusinessRuleException.Invalid("reauth_failed","Mật khẩu xác thực lại không đúng.");var a=await Account(id,ct);a.PasswordHash=hasher.HashPassword(a,i.NewPassword);a.MustChangePassword=i.MustChangePassword;a.CredentialVersion++;await Audit(actor,"PasswordReset","UserAccount",a.LoginName,null,ct);await db.SaveChangesAsync(ct); }
    public async Task<AdminPermissions> PermissionsAsync(string role,CancellationToken ct) { Role(role);var x=await db.RolePermissions.AsNoTracking().Where(x=>x.RoleCode==role).Select(x=>new AdminPermission(x.FeatureCode,x.ActionCode)).ToListAsync(ct);return new(role,x); }
    public async Task ReplacePermissionsAsync(int actor,string role,AdminPermissionsInput i,CancellationToken ct) { Role(role);if(role=="Admin")throw BusinessRuleException.Invalid("admin_permissions_locked","Không thể chỉnh sửa phân quyền của vai trò Admin.");var validActions=new HashSet<string>{"View","Create","Edit","Delete","Approve","Reject","Confirm","Export","Print"};if(i.Items is null||i.Items.Any(x=>x is null||string.IsNullOrWhiteSpace(x.Feature)||x.Feature.Trim().Length>50||!validActions.Contains(x.Action?.Trim()??"")))throw BusinessRuleException.Invalid("invalid_permission","Quyền không hợp lệ.");var items=i.Items.Select(x=>new AdminPermission(x.Feature.Trim().ToLowerInvariant(),x.Action.Trim())).Distinct().ToList();var viewable=items.Where(x=>x.Action=="View").Select(x=>x.Feature).ToHashSet();items=items.Where(x=>x.Action=="View"||viewable.Contains(x.Feature)).ToList();items=PermissionCatalog.WithRequired(role,items).ToList();var old=await db.RolePermissions.Where(x=>x.RoleCode==role).ToListAsync(ct);var before=PermissionSnapshot(role,old.Select(x=>new AdminPermission(x.FeatureCode,x.ActionCode)));db.RolePermissions.RemoveRange(old);db.RolePermissions.AddRange(items.Select(x=>new RolePermission{RoleCode=role,FeatureCode=x.Feature,ActionCode=x.Action,UpdatedByUserId=actor,UpdatedAtUtc=DateTime.UtcNow}));await Audit(actor,"PermissionsUpdated","Role",role,Changes(before,PermissionSnapshot(role,items)),ct);await db.SaveChangesAsync(ct); }
    /// <summary>Chỉ đọc: chưa có cấu hình thì trả về bộ mặc định, không ghi vào dữ liệu.</summary>
    public async Task<AdminCinemaSettings> SettingsAsync(CancellationToken ct) =>
        Settings(await db.CinemaSettings.AsNoTracking().OrderBy(x => x.CinemaSettingsId).FirstOrDefaultAsync(ct)
            ?? CinemaSetting.CreateDefault());

    public async Task<AdminCinemaSettings> UpdateSettingsAsync(int actor, AdminCinemaSettings input, CancellationToken ct)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.CinemaName) || string.IsNullOrWhiteSpace(input.Address))
            throw BusinessRuleException.Invalid("invalid_settings", "Tên rạp và địa chỉ không được để trống.");
        if (input.OpensAtLocal == input.ClosesAtLocal)
            throw BusinessRuleException.Invalid("invalid_hours", "Giờ mở cửa và đóng cửa phải khác nhau.");
        if (input.SeatHoldMinutes is < 1 or > 120 || input.SalesCutoffMinutes is < 0 or > 600 ||
            input.RefundCutoffMinutes is < 0 or > 10080 || input.FixedRefundFee is < 0 or > 10_000_000m ||
            input.GateOpensBeforeMinutes is < 0 or > 600 || input.GateClosesAfterStartMinutes is < 0 or > 600)
            throw BusinessRuleException.Invalid("invalid_policy", "Thông số chính sách rạp nằm ngoài giới hạn hợp lệ.");
        if (input.CloseGateEarly && GateWindow.Problem(input.GateOpensBeforeMinutes, input.GateClosesAfterStartMinutes) is { } problem)
            throw BusinessRuleException.Invalid("gate_window_too_short", problem);

        var settings = await db.CinemaSettings.OrderBy(x => x.CinemaSettingsId).FirstOrDefaultAsync(ct);
        if (settings is null)
            db.CinemaSettings.Add(settings = CinemaSetting.CreateDefault());
        if (!HotlineRules.IsValid(input.Hotline, settings.Hotline))
            throw BusinessRuleException.Invalid("invalid_hotline", HotlineRules.ErrorMessage);
        var before = Snapshot(settings);
        settings.CinemaName = input.CinemaName.Trim();
        settings.Address = input.Address.Trim();
        settings.Hotline = Blank(input.Hotline);
        settings.OpensAtLocal = input.OpensAtLocal;
        settings.ClosesAtLocal = input.ClosesAtLocal;
        settings.SeatHoldMinutes = input.SeatHoldMinutes;
        settings.SalesCutoffMinutes = input.SalesCutoffMinutes;
        settings.RefundCutoffMinutes = input.RefundCutoffMinutes;
        settings.FixedRefundFee = input.FixedRefundFee;
        settings.GateOpensBeforeMinutes = input.GateOpensBeforeMinutes;
        settings.GateClosesAfterStartMinutes = input.GateClosesAfterStartMinutes;
        settings.CloseGateEarly = input.CloseGateEarly;
        await Audit(actor, "SettingsUpdated", "CinemaSettings", settings.CinemaSettingsId.ToString(),
            Changes(before, Snapshot(settings)), ct);
        await db.SaveChangesAsync(ct);
        return Settings(settings);
    }

    /// <summary>Nhật ký lọc theo loại thao tác, khoảng ngày (giờ Việt Nam) và người thực hiện (tên hoặc tài khoản).</summary>
    public async Task<AdminAuditPage> AuditAsync(string? action, DateOnly? from, DateOnly? to, string? user, int page, int size,
        CancellationToken ct)
    {
        if (from > to)
            throw BusinessRuleException.Invalid("invalid_date_range", "\"Từ ngày\" phải trước hoặc bằng \"Đến ngày\".");
        page = Math.Clamp(page, 1, 100000);
        size = Math.Clamp(size, 1, 100);
        var logs = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(action))
            logs = logs.Where(x => x.ActionCode == action);
        if (from is { } first && first > DateOnly.MinValue)
        {
            DateTime since = ReportService.ToUtc(first);
            logs = logs.Where(x => x.OccurredAtUtc >= since);
        }
        if (to is { } last && last < DateOnly.MaxValue)
        {
            DateTime until = ReportService.ToUtc(last.AddDays(1));
            logs = logs.Where(x => x.OccurredAtUtc < until);
        }
        if (Blank(user) is { } name)
            logs = logs.Where(x => x.ActorUser != null && (x.ActorUser.LoginName.Contains(name) || x.ActorUser.DisplayName.Contains(name)));
        int total = await logs.CountAsync(ct);
        var rows = await logs.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.AuditLogId)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminAuditRow(x.AuditLogId, new DateTimeOffset(x.OccurredAtUtc, TimeSpan.Zero),
                x.ActorUser == null ? null : x.ActorUser.LoginName, x.ActionCode, x.EntityType, x.EntityKey, x.DetailsJson,
                x.ActorUser == null ? null : x.ActorUser.DisplayName)).ToListAsync(ct);
        return new(rows, total, page, size);
    }

    private static string Changes(IEnumerable<(string, object?)> before, IEnumerable<(string, object?)> after) =>
        AuditDetails.Json(new { changes = AuditDetails.Diff(before, after) });

    private static (string, object?)[] Snapshot(UserAccount account) =>
    [
        ("Tên đăng nhập", account.LoginName),
        ("Họ tên", account is { RoleCode: "Customer", Member: { } member } ? member.FullName : account.DisplayName),
        ("Email", account.Email), ("Số điện thoại", account.Phone), ("Mã nhân viên", account.EmployeeCode),
        ("Vai trò", account.RoleCode switch { "Manager" => "Quản lý", "Employee" => "Nhân viên", "Customer" => "Khách hàng", var role => role }),
        ("Trạng thái", account.IsActive ? "Đang hoạt động" : "Đã khóa")
    ];

    private static (string, object?)[] Snapshot(CinemaSetting settings) =>
    [
        ("Tên rạp", settings.CinemaName), ("Địa chỉ", settings.Address), ("Hotline", settings.Hotline),
        ("Giờ mở cửa", settings.OpensAtLocal), ("Giờ đóng cửa", settings.ClosesAtLocal),
        ("Giữ ghế (phút)", settings.SeatHoldMinutes), ("Ngừng bán trước giờ chiếu (phút)", settings.SalesCutoffMinutes),
        ("Hạn hoàn vé (phút)", settings.RefundCutoffMinutes), ("Phí hoàn vé (đ)", settings.FixedRefundFee),
        ("Mở soát vé sớm (phút)", settings.GateOpensBeforeMinutes), ("Đóng cổng sớm", settings.CloseGateEarly),
        ("Đóng cổng sau giờ bắt đầu (phút)", settings.GateClosesAfterStartMinutes)
    ];

    /// <summary>Mỗi chức năng một dòng, liệt kê các thao tác được phép bằng tiếng Việt.</summary>
    private static (string, object?)[] PermissionSnapshot(string role, IEnumerable<AdminPermission> items) =>
        items.GroupBy(item => item.Feature).Select(group => (
            PermissionCatalog.ForRole(role).FirstOrDefault(feature => feature.Code == group.Key)?.Label ?? group.Key,
            (object?)string.Join(", ", group.Select(item => item.Action)
                .OrderBy(action => PermissionCatalog.Actions.ToList().IndexOf(action)).Select(PermissionCatalog.ActionLabel)))).ToArray();

    private async Task<UserAccount> Account(int id,CancellationToken ct)=>await db.UserAccounts.Include(x=>x.Member).SingleOrDefaultAsync(x=>x.UserAccountId==id,ct)??throw BusinessRuleException.NotFound("account_not_found","Không tìm thấy tài khoản.");
    private async Task EnsureUniqueAsync(AdminAccountInput input,int? ignoredId,CancellationToken ct) {var login=input.LoginName.Trim();var email=Blank(input.Email);var phone=Blank(input.Phone);var code=Blank(input.EmployeeCode);if(await db.UserAccounts.AnyAsync(x=>x.UserAccountId!=ignoredId&&(x.LoginName==login||(email!=null&&x.Email==email)||(phone!=null&&x.Phone==phone)||(code!=null&&x.EmployeeCode==code)),ct))throw BusinessRuleException.Invalid("account_duplicate","Tên đăng nhập, email, số điện thoại hoặc mã nhân viên đã tồn tại.");}
    private Task Audit(int actor,string action,string type,string key,string? details,CancellationToken ct){db.AuditLogs.Add(new AuditLog{ActorUserId=actor,ActionCode=action,EntityType=type,EntityKey=key,DetailsJson=details,OccurredAtUtc=DateTime.UtcNow});return Task.CompletedTask;}
    private async Task<string> NextEmployeeCodeAsync(string role, CancellationToken ct)
    {
        string prefix = role switch { "Admin" => "AD", "Manager" => "QL", _ => "NV" };
        var codes = await db.UserAccounts.AsNoTracking().Where(x => x.EmployeeCode != null && x.EmployeeCode.StartsWith(prefix)).Select(x => x.EmployeeCode).ToListAsync(ct);
        int next = codes.Select(code => int.TryParse(code.Substring(prefix.Length), out int number) ? number : 0).DefaultIfEmpty(0).Max() + 1;
        return $"{prefix}{next:0000}";
    }
    private static void Role(string r){if(!Roles.Contains(r))throw BusinessRuleException.Invalid("invalid_role","Vai trò không hợp lệ.");}
    private static void Validate(AdminAccountInput i, bool password = true, bool allowCustomer = false)
    {
        if (!allowCustomer && string.IsNullOrWhiteSpace(i.Email))
            throw BusinessRuleException.Invalid("invalid_email", "Vui lòng nhập email.");
        if (!string.IsNullOrWhiteSpace(i.Email) && !System.Text.RegularExpressions.Regex.IsMatch(i.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw BusinessRuleException.Invalid("invalid_email", "Email không đúng định dạng (ví dụ: ten@domain.vn).");
        if (!string.IsNullOrWhiteSpace(i.Phone) && !System.Text.RegularExpressions.Regex.IsMatch(i.Phone.Trim(), @"^0[0-9]{9}$"))
            throw BusinessRuleException.Invalid("invalid_phone", "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
        if (string.IsNullOrWhiteSpace(i.LoginName) || string.IsNullOrWhiteSpace(i.DisplayName) ||
            (password && string.IsNullOrWhiteSpace(i.InitialPassword)))
            throw BusinessRuleException.Invalid("invalid_account", "Thiếu thông tin tài khoản bắt buộc.");
        if (!allowCustomer && !InternalLoginNameRules.IsValid(i.LoginName))
            throw BusinessRuleException.Invalid("invalid_login", InternalLoginNameRules.ErrorMessage);
        if (i.DisplayName.Trim().Length is < 2 or > 120)
            throw BusinessRuleException.Invalid("invalid_display_name", "Họ tên phải từ 2 đến 120 ký tự.");
        if (i.Email?.Trim().Length > 254)
            throw BusinessRuleException.Invalid("invalid_email", "Email tối đa 254 ký tự.");
        if (password)
            ValidatePassword(i.InitialPassword!);
        if (!allowCustomer)
            Role(i.Role);
    }

    private static void ValidatePassword(string? password)
    {
        if (!InternalPasswordRules.IsValid(password))
            throw BusinessRuleException.Invalid("weak_password", InternalPasswordRules.ErrorMessage);
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static AdminAccountRow Row(UserAccount x) =>
        new(x.UserAccountId, x.LoginName, x is { RoleCode: "Customer", Member: { } member } ? member.FullName : x.DisplayName,
            x.Email, x.Phone, x.EmployeeCode, x.RoleCode, x.IsActive, x.MustChangePassword, new DateTimeOffset(x.CreatedAtUtc, TimeSpan.Zero));

    private static AdminCinemaSettings Settings(CinemaSetting x) =>
        new(x.CinemaName, x.Address, x.Hotline, x.OpensAtLocal, x.ClosesAtLocal, x.SeatHoldMinutes, x.SalesCutoffMinutes,
            x.RefundCutoffMinutes, x.FixedRefundFee, x.GateOpensBeforeMinutes, x.GateClosesAfterStartMinutes, x.CloseGateEarly);
}
