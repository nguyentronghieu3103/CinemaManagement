using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Đổi số điện thoại, email của khách có tài khoản web. Dùng chung cho màn hình Tài khoản và Thành viên.</summary>
internal static class CustomerContact
{
    /// <summary>
    /// Kiểm tra rồi đổi trên cả tài khoản và hồ sơ hội viên; nơi gọi lưu và ghi nhật ký.
    /// Khách đăng nhập bằng số cũ thì tên đăng nhập đổi sang số mới. Tên đăng nhập là email thuộc tài khoản
    /// Google/Facebook, phải giữ nguyên để lần sau vẫn vào đúng hồ sơ; khách vẫn đăng nhập được bằng email mới.
    /// </summary>
    internal static async Task ApplyAsync(CinemaDbContext db, UserAccount account, string? rawPhone, string? rawEmail,
        CancellationToken ct)
    {
        var member = account.Member;
        string? phone = string.IsNullOrWhiteSpace(rawPhone) ? null : rawPhone.Trim();
        string? email = string.IsNullOrWhiteSpace(rawEmail) ? null : rawEmail.Trim().ToLowerInvariant();
        bool emailChanged = !string.Equals(email, account.Email, StringComparison.OrdinalIgnoreCase);
        if (phone is null && (account.Phone ?? member?.Phone) is not null)
            throw BusinessRuleException.Invalid("invalid_phone", CustomerPhoneRules.MissingNumberMessage);
        if (phone != account.Phone && !CustomerPhoneRules.IsValid(phone))
            throw BusinessRuleException.Invalid("invalid_phone", CustomerPhoneRules.InvalidNumberMessage);
        if (email is null && account.Email is not null)
            throw BusinessRuleException.Invalid("invalid_email", "Không được để trống email, vì khách cần email để lấy lại mật khẩu.");
        if (emailChanged && !CustomerAuthService.IsEmailValid(email))
            throw BusinessRuleException.Invalid("invalid_email", "Email không đúng định dạng (ví dụ: ten@domain.vn).");

        if (await db.UserAccounts.AnyAsync(other => other.UserAccountId != account.UserAccountId &&
                ((phone != null && (other.Phone == phone || other.LoginName == phone)) ||
                 (email != null && (other.Email == email || other.LoginName == email))), ct))
            throw BusinessRuleException.Invalid("account_duplicate", "Số điện thoại hoặc email đã thuộc tài khoản khác.");
        if (member is not null && await db.Members.AnyAsync(other => other.MemberId != member.MemberId &&
                ((email != null && other.Email == email) || (phone != null && other.Phone == phone)), ct))
            throw BusinessRuleException.Invalid("member_contact_duplicate", "Email hoặc số điện thoại đã thuộc hồ sơ hội viên khác.");

        string loginName = account.LoginName == account.Phone ? phone! : account.LoginName;
        if (account.LoginName != loginName || (emailChanged && account.LoginName.Contains('@')))
            account.CredentialVersion++;
        if (emailChanged)
            account.EmailVerifiedAtUtc = null;
        account.LoginName = loginName;
        account.Phone = phone;
        account.Email = email;
        if (member is not null)
        {
            member.Phone = phone ?? member.Phone;
            member.Email = email;
        }
    }
}
