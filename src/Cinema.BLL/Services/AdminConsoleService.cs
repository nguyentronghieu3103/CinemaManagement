using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class AdminConsoleService(CinemaDbContext db, IPasswordHasher<UserAccount> hasher)
{
    private static readonly string[] Roles = ["Employee", "Manager", "Admin"];
    public async Task<AdminAccountPage> AccountsAsync(string? search, string? role, bool? active, int page, int size, CancellationToken ct)
    { page = Math.Clamp(page,1,100000); size = Math.Clamp(size,1,100); var q=db.UserAccounts.AsNoTracking();
      if (!string.IsNullOrWhiteSpace(search)) { var s=search.Trim(); q=q.Where(x=>x.LoginName.Contains(s)||x.DisplayName.Contains(s)||(x.Email??"").Contains(s)); }
      if (!string.IsNullOrWhiteSpace(role)) q=q.Where(x=>x.RoleCode==role); if(active is not null) q=q.Where(x=>x.IsActive==active);
      var total=await q.CountAsync(ct); var rows=await q.OrderBy(x=>x.LoginName).Skip((page-1)*size).Take(size).Select(x=>new AdminAccountRow(x.UserAccountId,x.LoginName,x.DisplayName,x.Email,x.Phone,x.EmployeeCode,x.RoleCode,x.IsActive,x.MustChangePassword,new DateTimeOffset(x.CreatedAtUtc,TimeSpan.Zero))).ToListAsync(ct); return new(rows,total,page,size); }
    public async Task<AdminAccountRow> CreateAsync(int actor, AdminAccountInput i, CancellationToken ct)
    { Validate(i); await EnsureUniqueAsync(i, null, ct);
      var a=new UserAccount { LoginName=i.LoginName.Trim(),DisplayName=i.DisplayName.Trim(),Email=Blank(i.Email),Phone=Blank(i.Phone),EmployeeCode=Blank(i.EmployeeCode)??await NextEmployeeCodeAsync(i.Role,ct),RoleCode=i.Role,IsActive=true,MustChangePassword=true,CreatedAtUtc=DateTime.UtcNow }; a.PasswordHash=hasher.HashPassword(a,i.InitialPassword!); db.UserAccounts.Add(a); await Audit(actor,"AccountCreated","UserAccount",a.LoginName,null,ct); await db.SaveChangesAsync(ct); return Row(a); }
    public async Task<AdminAccountRow> UpdateAsync(int actor, int id, AdminAccountInput input, CancellationToken ct)
    {
        var account = await Account(id, ct);
        bool isCustomer = account.RoleCode == "Customer";
        Validate(input, false, isCustomer);
        await EnsureUniqueAsync(input, id, ct);
        string role = isCustomer ? "Customer" : input.Role;
        if (account.RoleCode == "Admin" && role != "Admin" &&
            await db.UserAccounts.CountAsync(a => a.RoleCode == "Admin" && a.IsActive, ct) <= 1)
            throw BusinessRuleException.Invalid("last_admin", "Không thể hạ quyền Admin cuối cùng.");

        string? email = Blank(input.Email);
        string? phone = Blank(input.Phone);
        if (isCustomer)
        {
            await db.Entry(account).Reference(a => a.Member).LoadAsync(ct);
            if (account.Member is { } member)
            {
                if (await db.Members.AnyAsync(m => m.MemberId != member.MemberId &&
                        ((email != null && m.Email == email) || (phone != null && m.Phone == phone)), ct))
                    throw BusinessRuleException.Invalid("member_contact_duplicate", "Email hoặc số điện thoại đã thuộc hồ sơ hội viên khác.");
                member.Email = email;
                member.Phone = phone ?? member.Phone;
                member.FullName = input.DisplayName.Trim();
            }
        }
        if (!string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase))
            account.EmailVerifiedAtUtc = null;
        account.LoginName = input.LoginName.Trim();
        account.DisplayName = input.DisplayName.Trim();
        account.Email = email;
        account.Phone = isCustomer ? phone ?? account.Phone : phone;
        if (!isCustomer)
            account.EmployeeCode = Blank(input.EmployeeCode) ?? account.EmployeeCode ?? await NextEmployeeCodeAsync(role, ct);
        account.RoleCode = role;
        account.CredentialVersion++;
        await Audit(actor, "AccountUpdated", "UserAccount", account.LoginName, null, ct);
        await db.SaveChangesAsync(ct);
        return Row(account);
    }
    public async Task DeleteAccountAsync(int actor,int id,CancellationToken ct)
    { if(actor==id)throw BusinessRuleException.Invalid("self_delete","Không thể tự xóa tài khoản đang đăng nhập."); var a=await Account(id,ct); if(a.RoleCode=="Admin"&&await db.UserAccounts.CountAsync(x=>x.RoleCode=="Admin"&&x.IsActive,ct)<=1)throw BusinessRuleException.Invalid("last_admin","Không thể xóa Admin cuối cùng."); bool hasData=await db.Orders.AnyAsync(o=>o.CreatedByUserId==id,ct)||await db.Shifts.AnyAsync(s=>s.EmployeeUserId==id||s.ReviewedByUserId==id,ct)||await db.RefundRequests.AnyAsync(r=>r.RequestedByUserId==id||r.ApprovedOrRejectedByUserId==id||r.ProcessedByUserId==id,ct)||await db.AuditLogs.AnyAsync(l=>l.ActorUserId==id,ct)||await db.StockMovements.AnyAsync(m=>m.CreatedByUserId==id,ct)||await db.Members.AnyAsync(m=>m.UserAccountId==id,ct); if(hasData)throw new BusinessRuleException("account_in_use","Tài khoản đã gắn với dữ liệu giao dịch/hội viên nên không thể xóa hẳn. Hãy dùng chức năng Khóa tài khoản."); db.UserAccounts.Remove(a); await Audit(actor,"AccountDeleted","UserAccount",a.LoginName,null,ct); await db.SaveChangesAsync(ct); }
    public async Task<AdminAccountRow> StatusAsync(int actor,int id,bool active,CancellationToken ct)
    { if(actor==id&&!active) throw BusinessRuleException.Invalid("self_disable","Không thể tự khóa tài khoản."); var a=await Account(id,ct);if(!active&&a.RoleCode=="Admin"&&await db.UserAccounts.CountAsync(x=>x.RoleCode=="Admin"&&x.IsActive,ct)<=1)throw BusinessRuleException.Invalid("last_admin","Không thể khóa Admin cuối cùng.");a.IsActive=active;a.CredentialVersion++;await Audit(actor,active?"AccountEnabled":"AccountDisabled","UserAccount",a.LoginName,null,ct);await db.SaveChangesAsync(ct);return Row(a); }
    public async Task ResetPasswordAsync(int actor,int id,AdminPasswordResetInput i,CancellationToken ct)
    { ValidatePassword(i.NewPassword); var requester=await Account(actor,ct);if(hasher.VerifyHashedPassword(requester,requester.PasswordHash,i.CurrentPassword)==PasswordVerificationResult.Failed)throw BusinessRuleException.Invalid("reauth_failed","Mật khẩu xác thực lại không đúng.");var a=await Account(id,ct);a.PasswordHash=hasher.HashPassword(a,i.NewPassword);a.MustChangePassword=i.MustChangePassword;a.CredentialVersion++;await Audit(actor,"PasswordReset","UserAccount",a.LoginName,null,ct);await db.SaveChangesAsync(ct); }
    public async Task<AdminPermissions> PermissionsAsync(string role,CancellationToken ct) { Role(role);var x=await db.RolePermissions.AsNoTracking().Where(x=>x.RoleCode==role).Select(x=>new AdminPermission(x.FeatureCode,x.ActionCode)).ToListAsync(ct);return new(role,x); }
    public async Task ReplacePermissionsAsync(int actor,string role,AdminPermissionsInput i,CancellationToken ct) { Role(role);if(role=="Admin")throw BusinessRuleException.Invalid("admin_permissions_locked","Không thể chỉnh sửa phân quyền của vai trò Admin.");var validActions=new HashSet<string>{"View","Create","Edit","Delete","Approve","Reject","Confirm","Export","Print"};if(i.Items is null||i.Items.Any(x=>x is null||string.IsNullOrWhiteSpace(x.Feature)||x.Feature.Trim().Length>50||!validActions.Contains(x.Action?.Trim()??"")))throw BusinessRuleException.Invalid("invalid_permission","Quyền không hợp lệ.");var items=i.Items.Select(x=>new AdminPermission(x.Feature.Trim().ToLowerInvariant(),x.Action.Trim())).Distinct().ToList();var viewable=items.Where(x=>x.Action=="View").Select(x=>x.Feature).ToHashSet();items=items.Where(x=>x.Action=="View"||viewable.Contains(x.Feature)).ToList();var old=db.RolePermissions.Where(x=>x.RoleCode==role);db.RolePermissions.RemoveRange(old);db.RolePermissions.AddRange(items.Select(x=>new RolePermission{RoleCode=role,FeatureCode=x.Feature,ActionCode=x.Action,UpdatedByUserId=actor,UpdatedAtUtc=DateTime.UtcNow}));await Audit(actor,"PermissionsUpdated","Role",role,null,ct);await db.SaveChangesAsync(ct); }
    public async Task<AdminCinemaSettings> SettingsAsync(CancellationToken ct) {var x=await GetOrCreateSettingsAsync(ct);return Settings(x);}
    public async Task<AdminCinemaSettings> UpdateSettingsAsync(int actor,AdminCinemaSettings i,CancellationToken ct) {if(i is null||string.IsNullOrWhiteSpace(i.CinemaName)||string.IsNullOrWhiteSpace(i.Address))throw BusinessRuleException.Invalid("invalid_settings","Tên rạp và địa chỉ không được để trống.");if(i.OpensAtLocal==i.ClosesAtLocal)throw BusinessRuleException.Invalid("invalid_hours","Giờ mở cửa và đóng cửa phải khác nhau.");if(i.SeatHoldMinutes<1||i.SeatHoldMinutes>120||i.SalesCutoffMinutes<0||i.SalesCutoffMinutes>600||i.RefundCutoffMinutes<0||i.RefundCutoffMinutes>10080||i.FixedRefundFee<0||i.FixedRefundFee>10_000_000m||i.GateOpensBeforeMinutes<0||i.GateOpensBeforeMinutes>600||i.GateClosesAfterStartMinutes<0||i.GateClosesAfterStartMinutes>600)throw BusinessRuleException.Invalid("invalid_policy","Thông số chính sách rạp nằm ngoài giới hạn hợp lệ.");var x=await GetOrCreateSettingsAsync(ct);x.CinemaName=i.CinemaName.Trim();x.Address=i.Address.Trim();x.Hotline=Blank(i.Hotline);x.OpensAtLocal=i.OpensAtLocal;x.ClosesAtLocal=i.ClosesAtLocal;x.SeatHoldMinutes=i.SeatHoldMinutes;x.SalesCutoffMinutes=i.SalesCutoffMinutes;x.RefundCutoffMinutes=i.RefundCutoffMinutes;x.FixedRefundFee=i.FixedRefundFee;x.GateOpensBeforeMinutes=i.GateOpensBeforeMinutes;x.GateClosesAfterStartMinutes=i.GateClosesAfterStartMinutes;await Audit(actor,"SettingsUpdated","CinemaSettings",x.CinemaSettingsId.ToString(),null,ct);await db.SaveChangesAsync(ct);return Settings(x);}
    public async Task<AdminAuditPage> AuditAsync(string? action, int page, int size, CancellationToken ct) { page=Math.Clamp(page,1,100000);size=Math.Clamp(size,1,100);var q=db.AuditLogs.AsNoTracking();if(!string.IsNullOrWhiteSpace(action))q=q.Where(x=>x.ActionCode==action);var total=await q.CountAsync(ct);var rows=await q.OrderByDescending(x=>x.OccurredAtUtc).Skip((page-1)*size).Take(size).Select(x=>new AdminAuditRow(x.AuditLogId,new DateTimeOffset(x.OccurredAtUtc,TimeSpan.Zero),x.ActorUser==null?null:x.ActorUser.LoginName,x.ActionCode,x.EntityType,x.EntityKey,x.DetailsJson)).ToListAsync(ct);return new(rows,total,page,size);}
    private async Task<UserAccount> Account(int id,CancellationToken ct)=>await db.UserAccounts.SingleOrDefaultAsync(x=>x.UserAccountId==id,ct)??throw BusinessRuleException.NotFound("account_not_found","Không tìm thấy tài khoản.");
    private async Task EnsureUniqueAsync(AdminAccountInput input,int? ignoredId,CancellationToken ct) {var login=input.LoginName.Trim();var email=Blank(input.Email);var phone=Blank(input.Phone);var code=Blank(input.EmployeeCode);if(await db.UserAccounts.AnyAsync(x=>x.UserAccountId!=ignoredId&&(x.LoginName==login||(email!=null&&x.Email==email)||(phone!=null&&x.Phone==phone)||(code!=null&&x.EmployeeCode==code)),ct))throw BusinessRuleException.Invalid("account_duplicate","Tên đăng nhập, email, số điện thoại hoặc mã nhân viên đã tồn tại.");}
    private async Task<CinemaSetting> GetOrCreateSettingsAsync(CancellationToken ct)
    {
        var settings = await db.CinemaSettings.OrderBy(x => x.CinemaSettingsId).FirstOrDefaultAsync(ct);
        if (settings is not null)
            return settings;

        settings = new CinemaSetting
        {
            CinemaSettingsId = 1,
            CinemaName = CustomerSettingsService.DefaultCinemaName,
            Address = "Chưa cấu hình",
            OpensAtLocal = new TimeOnly(8, 0),
            ClosesAtLocal = new TimeOnly(23, 0),
            SeatHoldMinutes = 10,
            SalesCutoffMinutes = 15,
            RefundCutoffMinutes = 30,
            FixedRefundFee = 0,
            GateOpensBeforeMinutes = 30,
            GateClosesAfterStartMinutes = 15
        };
        db.CinemaSettings.Add(settings);
        await db.SaveChangesAsync(ct);
        return settings;
    }
    private Task Audit(int actor,string action,string type,string key,string? details,CancellationToken ct){db.AuditLogs.Add(new AuditLog{ActorUserId=actor,ActionCode=action,EntityType=type,EntityKey=key,DetailsJson=details,OccurredAtUtc=DateTime.UtcNow});return Task.CompletedTask;}
    private async Task<string> NextEmployeeCodeAsync(string role, CancellationToken ct)
    {
        string prefix = role switch { "Admin" => "AD", "Manager" => "QL", _ => "NV" };
        var codes = await db.UserAccounts.AsNoTracking().Where(x => x.EmployeeCode != null && x.EmployeeCode.StartsWith(prefix)).Select(x => x.EmployeeCode).ToListAsync(ct);
        int next = codes.Select(code => int.TryParse(code.Substring(prefix.Length), out int number) ? number : 0).DefaultIfEmpty(0).Max() + 1;
        return $"{prefix}{next:0000}";
    }
    private static void Role(string r){if(!Roles.Contains(r))throw BusinessRuleException.Invalid("invalid_role","Vai trò không hợp lệ.");} private static void Validate(AdminAccountInput i,bool password=true,bool allowCustomer=false){if(!string.IsNullOrWhiteSpace(i.Email)&&!System.Text.RegularExpressions.Regex.IsMatch(i.Email.Trim(),@"^[^@\s]+@[^@\s]+\.[^@\s]+$"))throw BusinessRuleException.Invalid("invalid_email","Email không đúng định dạng (ví dụ: ten@domain.vn).");if(!string.IsNullOrWhiteSpace(i.Phone)&&!System.Text.RegularExpressions.Regex.IsMatch(i.Phone.Trim(),"^0[0-9]{9}$"))throw BusinessRuleException.Invalid("invalid_phone","Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");if(string.IsNullOrWhiteSpace(i.LoginName)||string.IsNullOrWhiteSpace(i.DisplayName)||(password&&string.IsNullOrWhiteSpace(i.InitialPassword)))throw BusinessRuleException.Invalid("invalid_account","Thiếu thông tin tài khoản bắt buộc.");var login=i.LoginName.Trim();if(!allowCustomer&&(login.Length<3||login.Length>50||!System.Text.RegularExpressions.Regex.IsMatch(login,@"^[A-Za-z0-9._-]+$")))throw BusinessRuleException.Invalid("invalid_login","Tên đăng nhập gồm 3–50 ký tự chữ, số, dấu chấm, gạch dưới hoặc gạch ngang (không dấu cách).");if(i.DisplayName.Trim().Length>120)throw BusinessRuleException.Invalid("invalid_display_name","Họ tên tối đa 120 ký tự.");if(!string.IsNullOrWhiteSpace(i.Email)&&i.Email.Trim().Length>254)throw BusinessRuleException.Invalid("invalid_email","Email tối đa 254 ký tự.");if(password)ValidatePassword(i.InitialPassword!);if(!allowCustomer)Role(i.Role);} private static void ValidatePassword(string? password){if(string.IsNullOrWhiteSpace(password)||password.Length<12||password.Length>128||!password.Any(char.IsUpper)||!password.Any(char.IsLower)||!password.Any(char.IsDigit))throw BusinessRuleException.Invalid("weak_password","Mật khẩu cần ít nhất 12 ký tự, gồm chữ hoa, chữ thường và số.");} private static string? Blank(string? s)=>string.IsNullOrWhiteSpace(s)?null:s.Trim(); private static AdminAccountRow Row(UserAccount x)=>new(x.UserAccountId,x.LoginName,x.DisplayName,x.Email,x.Phone,x.EmployeeCode,x.RoleCode,x.IsActive,x.MustChangePassword,new DateTimeOffset(x.CreatedAtUtc,TimeSpan.Zero)); private static AdminCinemaSettings Settings(CinemaSetting x)=>new(x.CinemaName,x.Address,x.Hotline,x.OpensAtLocal,x.ClosesAtLocal,x.SeatHoldMinutes,x.SalesCutoffMinutes,x.RefundCutoffMinutes,x.FixedRefundFee,x.GateOpensBeforeMinutes,x.GateClosesAfterStartMinutes);
}
