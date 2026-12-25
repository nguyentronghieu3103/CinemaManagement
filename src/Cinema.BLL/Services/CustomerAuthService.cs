using System.Data;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed record CustomerRegisterRequest(
    string Name,
    string Phone,
    string Email,
    string Password,
    bool TermsAccepted,
    string? OtpCode = null,
    DateOnly? BirthDate = null);

public sealed record CustomerLoginRequest(
    string Identity,
    string Password,
    bool RememberMe = true);

public sealed record CustomerUpdateProfileRequest(
    string Name,
    string Email,
    string Phone,
    string? NewPassword,
    DateOnly? BirthDate = null,
    string? CurrentPassword = null,
    string? ConfirmOtp = null,
    string? NewEmailOtp = null);

/// <summary>Các mã phải kiểm tra trước khi lưu hồ sơ. ConfirmEmail là email hiện tại, NewEmail là email mới; null là không cần mã đó.</summary>
public sealed record CustomerProfileCodes(string? ConfirmEmail, string? NewEmail);

public sealed record CustomerExternalIdentity(string Provider, string? Email, string? Name, string ExternalId);

public sealed record CustomerRedeemRequest(
    string RewardCode,
    long? ExpectedCost = null);

public sealed record CustomerUserDto(
    int UserAccountId,
    int MemberId,
    string MemberCode,
    string Name,
    string Phone,
    string Email,
    string Tier,
    long TierPoints,
    long Points,
    string JoinedAt,
    DateOnly? BirthDate = null,
    [property: JsonIgnore] int CredentialVersion = 0,
    bool MemberActive = true);

public sealed record CustomerTicketComboDto(
    string Name,
    int Qty,
    decimal LineTotal = 0);

public sealed record CustomerOrderTicketDto(
    string Code,
    string Movie,
    string Format,
    string Room,
    string Time,
    string Date,
    string[] Seats,
    decimal Total,
    string Status,
    IReadOnlyList<CustomerTicketComboDto> Combos,
    bool IsUpcoming = false,
    string? OrderCode = null,
    string? RefundNote = null,
    string? QrPayload = null);

public sealed record CustomerPointHistoryDto(
    int Id,
    string EntryType,
    long PointsDelta,
    string Note,
    string CreatedAt);

public sealed record CustomerMonthlySpendDto(
    string Label,
    decimal Amount,
    int Orders);

public sealed record CustomerDashboardStatsDto(
    int TotalOrders,
    int TotalTickets,
    int UpcomingTickets,
    decimal TotalSpent,
    int TotalCombos,
    IReadOnlyList<CustomerMonthlySpendDto> MonthlySpending);

public sealed record CustomerProfileDetailDto(
    CustomerUserDto User,
    IReadOnlyList<CustomerOrderTicketDto> Tickets,
    IReadOnlyList<CustomerPointHistoryDto> PointHistory,
    CustomerDashboardStatsDto Stats,
    IReadOnlyList<CustomerPaymentNoticeDto> PaymentNotices,
    IReadOnlyList<CustomerRewardDto> Rewards,
    IReadOnlyList<CustomerOfferDto> Offers);

/// <summary>Giao dịch VNPAY không thành vé. State theo PosVnpayLookupState, cùng trạng thái Nhân viên tra được tại quầy.</summary>
public sealed record CustomerPaymentNoticeDto(string OrderCode, string? Movie, string? Time, decimal Amount, bool IsAddOn,
    string State, string Title, string Message);

public sealed record CustomerAuthResult<T>(
    bool Ok,
    string? Error = null,
    T? Data = default);

public sealed record CustomerRedeemResultDto(
    long RemainingPoints,
    string VoucherCode,
    string Message);

public sealed class CustomerAuthService(
    CinemaDbContext db,
    IPasswordHasher<UserAccount> passwordHasher,
    LoyaltyRewardOptions rewardOptions)
{
    private static readonly Regex VnPhoneRegex = new(@"^0(3|5|7|8|9)\d{8}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$", RegexOptions.Compiled);
    private static readonly Regex StrongPasswordRegex = new(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9\s]).{8,}$", RegexOptions.Compiled);

    private const string LockedMessage = "Tài khoản đang bị khóa, liên hệ rạp để được hỗ trợ.";
    public const string InactiveMemberMessage = "Hồ sơ hội viên đang ngừng, liên hệ rạp để mở lại.";
    /// <summary>Đuôi email tạm của tài khoản Google/Facebook không chia sẻ email. Không gửi thư tới đây được.</summary>
    private const string PlaceholderEmailSuffix = "@oauth.storylinecinema.vn";

    public const string StrongPasswordErrorMessage = "Mật khẩu phải từ 8 ký tự trở lên, gồm chữ HOA, chữ thường, chữ số và ký tự đặc biệt.";

    internal static bool IsPhoneValid(string? phone) => phone is not null && VnPhoneRegex.IsMatch(phone);

    internal static bool IsEmailValid(string? email) => email is not null && EmailRegex.IsMatch(email);

    public static bool IsStrongPassword(string? password) =>
        !string.IsNullOrEmpty(password) && StrongPasswordRegex.IsMatch(password);

    public async Task<bool> IsEmailAvailableForRegistrationAsync(string email, CancellationToken ct = default)
    {
        string normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (!EmailRegex.IsMatch(normalized)) return false;
        bool inUsers = await db.UserAccounts.AsNoTracking().AnyAsync(u => u.Email == normalized || u.LoginName == normalized, ct);
        bool inMembers = await db.Members.AsNoTracking().AnyAsync(m => m.Email != null && m.Email == normalized, ct);
        return !inUsers && !inMembers;
    }

    public async Task<CustomerAuthResult<bool>> CheckRegistrationAvailabilityAsync(
        string email,
        string? phone,
        CancellationToken ct = default)
    {
        string normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (!EmailRegex.IsMatch(normalizedEmail))
            return new(false, "Địa chỉ email không đúng định dạng.");

        string cleanedPhone = CleanPhone(phone);
        if (!string.IsNullOrEmpty(cleanedPhone) && !VnPhoneRegex.IsMatch(cleanedPhone))
            return new(false, "Số điện thoại không hợp lệ (cần 10 số, đầu 03/05/07/08/09).");

        bool accountExists = await db.UserAccounts.AsNoTracking().AnyAsync(u =>
            u.Email == normalizedEmail || u.LoginName == normalizedEmail ||
            (cleanedPhone != "" && (u.Phone == cleanedPhone || u.LoginName == cleanedPhone)), ct);
        if (accountExists)
            return new(false, "Email hoặc số điện thoại đã thuộc một tài khoản Web.");

        var matches = await MatchingMembers(normalizedEmail, cleanedPhone).AsNoTracking().ToListAsync(ct);
        if (matches is [{ IsActive: false, UserAccountId: null } inactive] && inactive.Phone == cleanedPhone &&
            string.Equals(inactive.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
            return new(false, "Hồ sơ hội viên của bạn đang ngừng. Liên hệ rạp để mở lại rồi đăng ký.");
        if (matches.Count > 0 && !CanLink(matches, normalizedEmail, cleanedPhone))
            return new(false, "Hồ sơ tại quầy cần đúng cả email và số điện thoại. Liên hệ rạp nếu thiếu hoặc cần đổi thông tin.");

        return new(true, null, true);
    }

    public string? ValidateRegistrationInput(CustomerRegisterRequest req)
    {
        string name = (req.Name ?? string.Empty).Trim();
        string phone = CleanPhone(req.Phone);
        string email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        string password = req.Password ?? string.Empty;

        if (name.Length < 2) return "Họ và tên cần ít nhất 2 ký tự.";
        if (!VnPhoneRegex.IsMatch(phone)) return "Số điện thoại không hợp lệ (cần 10 số, đầu 03/05/07/08/09).";
        if (!EmailRegex.IsMatch(email)) return "Địa chỉ email không đúng định dạng.";
        if (!IsStrongPassword(password)) return StrongPasswordErrorMessage;
        if (!req.TermsAccepted) return "Vui lòng đồng ý điều khoản thành viên.";
        if (!IsBirthDateValid(req.BirthDate)) return "Ngày sinh không hợp lệ.";
        return null;
    }

    public async Task<bool> CustomerEmailExistsAsync(string email, CancellationToken ct = default)
    {
        string normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (!EmailRegex.IsMatch(normalized)) return false;
        return await db.UserAccounts.AsNoTracking()
            .AnyAsync(u => u.RoleCode == "Customer" && u.IsActive && (u.Email == normalized || u.LoginName == normalized), ct);
    }

    public async Task<CustomerAuthResult<string>> ResolvePasswordResetTargetAsync(
        string identity,
        CancellationToken ct = default)
    {
        string normalizedEmail = (identity ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalizedEmail) || !EmailRegex.IsMatch(normalizedEmail))
            return new(false, "Vui lòng nhập đúng địa chỉ Email đã đăng ký.");

        var account = await db.UserAccounts.AsNoTracking()
            .FirstOrDefaultAsync(u => u.RoleCode == "Customer" && u.IsActive &&
                (u.Email == normalizedEmail || u.LoginName == normalizedEmail), ct);

        if (account is null)
            return new(false, "Không tìm thấy tài khoản hội viên nào sử dụng email này.");

        return new(true, null, normalizedEmail);
    }

    public async Task<CustomerAuthResult<bool>> ResetPasswordByEmailAsync(
        string email,
        string newPassword,
        CancellationToken ct = default)
    {
        string normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (!EmailRegex.IsMatch(normalized))
            return new(false, "Địa chỉ email không hợp lệ.");
        if (!IsStrongPassword(newPassword))
            return new(false, StrongPasswordErrorMessage);

        var account = await db.UserAccounts
            .FirstOrDefaultAsync(u => u.RoleCode == "Customer" && u.IsActive && (u.Email == normalized || u.LoginName == normalized), ct);

        if (account is null)
            return new(false, "Không tìm thấy tài khoản khách hàng gắn với email này.");

        account.PasswordHash = passwordHasher.HashPassword(account, newPassword);
        account.MustChangePassword = false;
        account.CredentialVersion++;
        await db.SaveChangesAsync(ct);
        return new(true, null, true);
    }

    public async Task<CustomerAuthResult<CustomerUserDto>> RegisterAsync(
        CustomerRegisterRequest req,
        CancellationToken ct = default)
    {
        if (ValidateRegistrationInput(req) is { } error)
            return new(false, error);

        string phone = CleanPhone(req.Phone);
        return await CreateCustomerAsync(req.Name.Trim(), phone, req.Email.Trim().ToLowerInvariant(), phone, req.Password,
            req.BirthDate, "Điểm chào mừng hội viên mới đăng ký trực tuyến", ct);
    }

    private async Task<CustomerAuthResult<CustomerUserDto>> CreateCustomerAsync(string name, string phone, string email,
        string loginName, string password, DateOnly? birthDate, string welcomeNote, CancellationToken ct)
    {
        DateTime nowUtc = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var availability = await CheckRegistrationAvailabilityAsync(email, phone, ct);
            if (!availability.Ok)
                return new(false, availability.Error);
            var matched = await MatchingMembers(email, phone).SingleOrDefaultAsync(ct);

            var account = new UserAccount
            {
                LoginName = loginName,
                DisplayName = name,
                Email = email,
                Phone = phone,
                EmailVerifiedAtUtc = nowUtc,
                RoleCode = "Customer",
                IsActive = true,
                MustChangePassword = false,
                CreatedAtUtc = nowUtc
            };
            account.PasswordHash = passwordHasher.HashPassword(account, password);
            db.UserAccounts.Add(account);
            await db.SaveChangesAsync(ct);

            Member member;
            if (matched is not null)
            {
                member = matched;
                member.UserAccountId = account.UserAccountId;
                member.BirthDate ??= birthDate;
                await db.SaveChangesAsync(ct);
            }
            else
            {
                member = new Member
                {
                    MemberCode = await GenerateUniqueMemberCodeAsync(ct),
                    UserAccountId = account.UserAccountId,
                    FullName = name,
                    Phone = phone,
                    Email = email,
                    BirthDate = birthDate,
                    TermsAcceptedAtUtc = nowUtc,
                    TermsVersion = "1",
                    TierCode = "Silver",
                    IsActive = true,
                    JoinedAtUtc = nowUtc
                };
                db.Members.Add(member);
                await db.SaveChangesAsync(ct);
                db.PointTransactions.Add(new PointTransaction
                {
                    MemberId = member.MemberId,
                    EntryType = "Adjust",
                    TierPointsDelta = 50,
                    SpendablePointsDelta = 50,
                    Note = welcomeNote,
                    CreatedByUserId = account.UserAccountId,
                    CreatedAtUtc = nowUtc
                });
                await db.SaveChangesAsync(ct);
                await db.Entry(member).ReloadAsync(ct);
            }

            await tx.CommitAsync(ct);
            return new(true, null, MapUser(account, member));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<CustomerAuthResult<CustomerUserDto>> LoginAsync(
        CustomerLoginRequest req,
        CancellationToken ct = default)
    {
        string raw = (req.Identity ?? string.Empty).Trim();
        string cleanedPhone = CleanPhone(raw);
        string lower = raw.ToLowerInvariant();
        string password = req.Password ?? string.Empty;

        if (string.IsNullOrEmpty(raw) || password.Length < 6)
            return new(false, "Vui lòng nhập đúng số điện thoại/email và mật khẩu (tối thiểu 6 ký tự).");

        var account = await db.UserAccounts
            .Include(u => u.Member)
            .OrderByDescending(u => u.IsActive)
            .FirstOrDefaultAsync(u =>
                u.RoleCode == "Customer" &&
                (u.Phone == cleanedPhone || u.LoginName == cleanedPhone || u.LoginName == lower || u.Email == lower), ct);

        if (account is null)
            return new(false, "Tài khoản không tồn tại. Nếu bạn mới dùng lần đầu, hãy chọn Đăng ký ngay!");

        var verify = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (verify == PasswordVerificationResult.Failed)
            return new(false, "Mật khẩu chưa chính xác. Vui lòng kiểm tra lại.");
        if (!account.IsActive)
            return new(false, LockedMessage);

        if (verify == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = passwordHasher.HashPassword(account, password);
            await db.SaveChangesAsync(ct);
        }

        var member = account.Member ?? await db.Members.FirstOrDefaultAsync(m => m.UserAccountId == account.UserAccountId, ct);
        if (member is null)
            return new(false, "Hồ sơ hội viên chưa được liên kết. Vui lòng liên hệ quầy CSKH.");

        return new(true, null, MapUser(account, member));
    }

    /// <summary>Đăng nhập tài khoản Google/Facebook đã có. Ok mà không có Data nghĩa là lần đầu, còn thiếu số điện thoại.</summary>
    public async Task<CustomerAuthResult<CustomerUserDto>> LoginExternalAsync(
        CustomerExternalIdentity identity,
        CancellationToken ct = default)
    {
        string normalizedEmail = ExternalEmail(identity);

        // 1. Existing Customer account by email
        var existingAccount = await db.UserAccounts
            .Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.RoleCode == "Customer" && u.IsActive &&
                                      (u.Email == normalizedEmail || u.LoginName == normalizedEmail), ct);
        if (existingAccount?.Member is not null)
            return new(true, null, MapUser(existingAccount, existingAccount.Member));

        // Email is held by a staff, locked or unlinked account -> never sign in to it, and creating a second one would break UX_UserAccounts_Email
        var emailOwner = await db.UserAccounts.AsNoTracking()
            .Where(u => u.Email == normalizedEmail || u.LoginName == normalizedEmail)
            .Select(u => new { u.RoleCode, u.IsActive })
            .FirstOrDefaultAsync(ct);
        if (emailOwner is not null)
            return new(false, emailOwner.RoleCode != "Customer"
                ? "Email này đang thuộc tài khoản nhân viên nên không thể đăng nhập trang khách hàng. Vui lòng dùng email khác."
                : !emailOwner.IsActive
                    ? LockedMessage
                    : "Hồ sơ hội viên chưa được liên kết. Vui lòng liên hệ quầy CSKH.");

        return new(true);
    }

    public async Task<CustomerAuthResult<CustomerUserDto>> RegisterExternalAsync(
        CustomerExternalIdentity identity,
        string? phone,
        CancellationToken ct = default)
    {
        // Có thể tài khoản vừa được tạo ở tab khác
        var existing = await LoginExternalAsync(identity, ct);
        if (!existing.Ok || existing.Data is not null)
            return existing;

        string cleanedPhone = CleanPhone(phone);
        if (!VnPhoneRegex.IsMatch(cleanedPhone))
            return new(false, "Số điện thoại không hợp lệ (cần 10 số, đầu 03/05/07/08/09).");
        if (await db.UserAccounts.AsNoTracking().AnyAsync(u => u.Phone == cleanedPhone || u.LoginName == cleanedPhone, ct))
            return new(false, "Số điện thoại này đã thuộc một tài khoản khác. Hãy đăng nhập bằng số đó hoặc liên hệ rạp.");

        string email = ExternalEmail(identity);
        string name = (identity.Name ?? string.Empty).Trim();
        return await CreateCustomerAsync(name.Length < 2 ? $"Thành Viên {identity.Provider}" : name, cleanedPhone, email, email,
            Guid.NewGuid().ToString("N"), null, $"Điểm chào mừng hội viên đăng nhập qua {identity.Provider}", ct);
    }

    private static string ExternalEmail(CustomerExternalIdentity identity)
    {
        string email = (identity.Email ?? string.Empty).Trim().ToLowerInvariant();
        return EmailRegex.IsMatch(email) ? email
            : $"{identity.Provider.ToLowerInvariant()}_{identity.ExternalId}{PlaceholderEmailSuffix}";
    }

    public Task<bool> IsSessionValidAsync(int id, int credentialVersion, CancellationToken ct) =>
        db.UserAccounts.AsNoTracking().AnyAsync(u => u.UserAccountId == id && u.RoleCode == "Customer" &&
            u.IsActive && u.CredentialVersion == credentialVersion, ct);

    public async Task<CustomerUserDto?> GetUserSummaryAsync(int userAccountId, CancellationToken ct = default)
    {
        var account = await db.UserAccounts.AsNoTracking()
            .Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.UserAccountId == userAccountId && u.RoleCode == "Customer" && u.IsActive, ct);

        if (account?.Member is null) return null;
        return MapUser(account, account.Member);
    }

    public async Task<CustomerProfileDetailDto?> GetProfileDetailAsync(int userAccountId, CancellationToken ct = default)
    {
        var account = await db.UserAccounts.AsNoTracking()
            .Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.UserAccountId == userAccountId && u.RoleCode == "Customer" && u.IsActive, ct);

        if (account?.Member is null) return null;
        var member = account.Member;
        DateTime nowUtc = DateTime.UtcNow;
        int gateClosesAfter = (await db.CinemaSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? CinemaSetting.CreateDefault())
            .GateClosesAfterStartMinutes;

        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.MemberId == member.MemberId && o.ShowtimeId != null && !o.PaymentNeedsReview &&
                o.TicketOrderNavigations.Any())
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenByDescending(o => o.OrderId)
            .Take(25)
            .Select(o => new
            {
                o.OrderId,
                o.OrderCode,
                TotalAmount = o.TotalAmount ?? o.Subtotal,
                o.Status,
                MovieTitle = o.Showtime.Movie.Title,
                o.Showtime.FormatCode,
                Room = o.Showtime.Auditorium.AuditoriumName,
                o.Showtime.StartsAtUtc,
                ShowtimeCancelled = o.Showtime.SalesStatus == "Cancelled",
                Tickets = db.Tickets
                    .Where(t => t.OrderId == o.OrderId)
                    .OrderBy(t => t.SeatCodeAtSale)
                    .Select(t => new
                    {
                        t.TicketCode,
                        t.QrToken,
                        t.SeatCodeAtSale,
                        t.CheckedInAtUtc,
                        t.CancelledAtUtc
                    }).ToList(),
                Combos = o.OrderProducts.Select(op => new
                {
                    op.Product.ProductName,
                    op.Quantity,
                    LineTotal = op.LineAmount ?? (op.UnitPrice * op.Quantity)
                }).ToList(),
                o.PaymentMethod,
                Refunds = o.RefundRequests.ToList(),
                HasCompletedRefund = o.Status == "Refunded" || o.RefundRequests.Any(r => r.Status == "Refunded" && !r.IsRecordedInstallment)
            })
            .ToListAsync(ct);

        var ticketDtos = orders
            .Select(o =>
            {
                var local = ToLocal(o.StartsAtUtc);
                bool isCancelled = o.HasCompletedRefund || o.Tickets.All(t => t.CancelledAtUtc != null);
                var attendance = TicketAttendance.Of(o.Tickets, t => t.CancelledAtUtc != null, t => t.CheckedInAtUtc != null,
                    o.StartsAtUtc, gateClosesAfter, nowUtc);
                var refund = RefundPolicy.Latest(o.Refunds);
                bool refundOpen = refund?.Status is "Pending" or "Approved";
                string status = isCancelled
                    ? "Đã hủy / hoàn vé"
                    : refundOpen
                        ? RefundPolicy.CustomerStatus(o.ShowtimeCancelled, refund!.IsDisruption, refund.Status == "Approved")
                    : o.ShowtimeCancelled ? "Suất chiếu đã hủy"
                    : attendance.Status
                        ?? (refund?.Status == "Rejected" ? RefundPolicy.RejectedStatus : "Hợp lệ · Chưa check-in");

                // Nhóm đến lẻ thì đơn vẫn ở mục sắp tới cho đến khi vào đủ hoặc cổng đóng.
                bool isUpcoming = !isCancelled && !o.ShowtimeCancelled && !refundOpen && attendance.CanStillEnter;

                return new CustomerOrderTicketDto(
                    o.Tickets[0].TicketCode ?? o.OrderCode,
                    o.MovieTitle,
                    o.FormatCode,
                    o.Room,
                    local.ToString("HH:mm"),
                    local.ToString("dd/MM/yyyy"),
                    o.Tickets.Select(t => t.SeatCodeAtSale).OrderBy(s => s).ToArray(),
                    o.TotalAmount,
                    status,
                    o.Combos.Select(c => new CustomerTicketComboDto(c.ProductName, c.Quantity, c.LineTotal)).ToArray(),
                    isUpcoming,
                    o.OrderCode,
                    RefundPolicy.CustomerNote(o.OrderCode, o.PaymentMethod, o.Refunds),
                    // Cùng mã QR với trang Tra cứu: chung cho mọi vé còn được vào cổng.
                    isUpcoming
                        ? OrderTicketQr.Create(o.Tickets.Where(t => t.CancelledAtUtc == null && t.CheckedInAtUtc == null).Select(t => t.QrToken))
                        : null);
            })
            .ToArray();

        // Aggregate real dashboard KPIs across paid member orders in SQL Server
        var memberOrdersSummary = await db.Orders.AsNoTracking()
            .Where(o => o.MemberId == member.MemberId && o.Status == "Paid" && !o.PaymentNeedsReview)
            .Select(o => new
            {
                o.OrderId,
                Amount = o.TotalAmount ?? o.Subtotal,
                o.CreatedAtUtc,
                StartsAtUtc = o.Showtime != null ? (DateTime?)o.Showtime.StartsAtUtc : null,
                ShowtimeCancelled = o.Showtime != null && o.Showtime.SalesStatus == "Cancelled",
                HasPendingRefund = o.RefundRequests.Any(r => r.Status == "Approved" || r.Status == "Pending"),
                TicketCount = db.Tickets.Count(t => t.OrderId == o.OrderId && t.CancelledAtUtc == null),
                UncheckedTicketCount = db.Tickets.Count(t => t.OrderId == o.OrderId && t.CancelledAtUtc == null && t.CheckedInAtUtc == null),
                ComboQty = o.OrderProducts.Sum(op => (int?)op.Quantity) ?? 0
            })
            .ToListAsync(ct);

        var localNow = ToLocal(nowUtc);
        var monthlySpending = new List<CustomerMonthlySpendDto>(6);
        for (int i = 5; i >= 0; i--)
        {
            var m = localNow.AddMonths(-i);
            var monthOrders = memberOrdersSummary.Where(o =>
            {
                var d = ToLocal(o.CreatedAtUtc);
                return d.Year == m.Year && d.Month == m.Month;
            }).ToList();

            monthlySpending.Add(new CustomerMonthlySpendDto(
                $"T{m.Month:00}/{m.Year % 100:00}",
                monthOrders.Sum(x => x.Amount),
                monthOrders.Count));
        }

        int upcomingTickets = memberOrdersSummary
            .Where(x => !x.HasPendingRefund && !x.ShowtimeCancelled && x.StartsAtUtc.HasValue &&
                !TicketAttendance.GateClosed(x.StartsAtUtc.Value, gateClosesAfter, nowUtc))
            .Sum(x => x.UncheckedTicketCount);

        var stats = new CustomerDashboardStatsDto(
            TotalOrders: memberOrdersSummary.Count,
            TotalTickets: memberOrdersSummary.Sum(x => x.TicketCount),
            UpcomingTickets: upcomingTickets,
            TotalSpent: memberOrdersSummary.Sum(x => x.Amount),
            TotalCombos: memberOrdersSummary.Sum(x => x.ComboQty),
            MonthlySpending: monthlySpending);

        var pointHistory = await db.PointTransactions.AsNoTracking()
            .Where(pt => pt.MemberId == member.MemberId)
            .OrderByDescending(pt => pt.CreatedAtUtc)
            .Take(25)
            .Select(pt => new
            {
                pt.PointTransactionId,
                pt.EntryType,
                pt.SpendablePointsDelta,
                pt.Note,
                pt.CreatedAtUtc
            })
            .ToListAsync(ct);

        var historyDtos = pointHistory.Select(pt => new CustomerPointHistoryDto(
            pt.PointTransactionId,
            pt.EntryType,
            pt.SpendablePointsDelta,
            string.IsNullOrWhiteSpace(pt.Note) ? pt.EntryType : pt.Note,
            ToLocal(pt.CreatedAtUtc).ToString("dd/MM/yyyy HH:mm"))).ToArray();

        var payments = await (from payment in db.WebVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.State != "Paid" && (payment.State != "Waiting" || payment.ExpiresAtUtc <= nowUtc) &&
                (order.MemberId == member.MemberId || order.CreatedByUserId == userAccountId)
            // Khoản có thể đã trừ tiền đứng trước, để các lượt chưa thu tiền không đẩy nó khỏi danh sách.
            orderby payment.State == "Review" ? 0 : payment.State == "Waiting" ? 1 : payment.State == "Resolved" ? 2 : 3,
                payment.CreatedAtUtc descending
            select new
            {
                order.OrderCode, payment.Amount, payment.State, payment.ExpiresAtUtc, payment.Purpose, Movie = order.Showtime.Movie.Title,
                StartsAtUtc = (DateTime?)order.Showtime.StartsAtUtc
            }).Take(20).ToListAsync(ct);
        var notices = payments.Select(payment =>
        {
            string state = VnpayAttempts.CustomerState(payment.State, payment.ExpiresAtUtc, nowUtc);
            var (title, message) = state switch
            {
                PosVnpayLookupState.Refunded => ("Rạp đã hoàn tiền", "Rạp đã hoàn lại tiền của giao dịch này."),
                PosVnpayLookupState.NotCharged => ("Chưa thu tiền", "Giao dịch không thành công hoặc đã hủy. Bạn chưa bị trừ tiền."),
                _ => ("Chờ rạp đối soát", (payment.State == "Waiting" ? "VNPAY chưa báo kết quả." : "Giao dịch chưa ra vé.") +
                    " Rạp sẽ kiểm tra và hoàn lại nếu bạn đã bị trừ tiền.")
            };
            return new CustomerPaymentNoticeDto(payment.OrderCode, payment.Movie,
                payment.StartsAtUtc is { } start ? ToLocal(start).ToString("HH:mm dd/MM/yyyy") : null, payment.Amount,
                payment.Purpose == "AddOn", state, title, message);
        }).ToArray();

        var rewards = await CustomerRewards.CatalogAsync(db, rewardOptions, ct);
        var offers = await CustomerRewards.OffersAsync(db, member.MemberId, rewards, ct);
        return new CustomerProfileDetailDto(MapUser(account, member), ticketDtos, historyDtos, stats, notices, rewards, offers);
    }

    private const string NoMailboxMessage = "Tài khoản chưa có email nhận được mã. Hãy đổi sang email của bạn trước.";

    private static bool IsPlaceholderEmail(string? email) =>
        email is not null && email.EndsWith(PlaceholderEmailSuffix, StringComparison.OrdinalIgnoreCase);

    internal static bool CanReceiveMail(string? email) => IsEmailValid(email) && !IsPlaceholderEmail(email);

    /// <summary>Email sẽ nhận mã khi khách sửa hồ sơ: email hiện tại, hoặc email mới nếu có truyền vào.</summary>
    public async Task<CustomerAuthResult<string>> ResolveProfileCodeTargetAsync(int userAccountId, string? newEmail, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(newEmail))
        {
            string? current = await db.UserAccounts.AsNoTracking().Where(u => u.UserAccountId == userAccountId)
                .Select(u => u.Email).SingleOrDefaultAsync(ct);
            return CanReceiveMail(current) ? new(true, null, current) : new(false, NoMailboxMessage);
        }

        string email = newEmail.Trim().ToLowerInvariant();
        if (!CanReceiveMail(email))
            return new(false, "Email không đúng định dạng.");
        bool taken = await db.UserAccounts.AsNoTracking().AnyAsync(u => u.UserAccountId != userAccountId &&
                (u.Email == email || u.LoginName == email), ct) ||
            await db.Members.AsNoTracking().AnyAsync(m => m.UserAccountId != userAccountId && m.Email == email, ct);
        return taken ? new(false, "Email này đã thuộc về tài khoản hội viên khác.") : new(true, null, email);
    }

    public async Task<CustomerAuthResult<CustomerUserDto>> UpdateProfileAsync(
        int userAccountId,
        CustomerUpdateProfileRequest req,
        Func<CustomerProfileCodes, string?> checkCodes,
        CancellationToken ct = default)
    {
        string name = (req.Name ?? string.Empty).Trim();
        string phone = CleanPhone(req.Phone);
        string email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        string newPass = req.NewPassword ?? string.Empty;

        if (name.Length < 2)
            return new(false, "Họ và tên cần ít nhất 2 ký tự.");
        if (!VnPhoneRegex.IsMatch(phone))
            return new(false, "Số điện thoại không hợp lệ (10 số, đầu 03/05/07/08/09).");
        if (!EmailRegex.IsMatch(email))
            return new(false, "Email không đúng định dạng.");
        if (!string.IsNullOrEmpty(newPass) && !IsStrongPassword(newPass))
            return new(false, StrongPasswordErrorMessage);

        if (!IsBirthDateValid(req.BirthDate))
            return new(false, "Ngày sinh không hợp lệ.");

        var account = await db.UserAccounts
            .Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.UserAccountId == userAccountId && u.RoleCode == "Customer" && u.IsActive, ct);

        if (account?.Member is null)
            return new(false, "Không tìm thấy tài khoản hội viên.");

        bool conflictAccount = await db.UserAccounts.AsNoTracking().AnyAsync(u =>
            u.UserAccountId != userAccountId &&
            (u.Phone == phone || u.Email == email || u.LoginName == phone || u.LoginName == email), ct);
        bool conflictMember = await db.Members.AsNoTracking().AnyAsync(m =>
            m.MemberId != account.Member.MemberId &&
            (m.Phone == phone || (m.Email != null && m.Email == email)), ct);
        if (conflictAccount || conflictMember)
            return new(false, "Số điện thoại hoặc Email này đã thuộc về tài khoản hội viên khác.");

        if (req.BirthDate is { } birth && account.Member.BirthDate is { } previousBirth && birth != previousBirth)
            return new(false, "Ngày sinh đã được lưu. Liên hệ rạp nếu cần điều chỉnh.");

        bool emailChanged = !string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase);
        bool passwordChanged = !string.IsNullOrEmpty(newPass);

        // Đổi email cũng phải xác nhận chủ tài khoản, vì ai giữ email mới thì lấy lại được mật khẩu.
        // Tài khoản chỉ có email tạm thì không có mật khẩu lẫn hộp thư để xác nhận, nên chỉ cần mã của email mới.
        bool needsOwner = passwordChanged || (emailChanged && !IsPlaceholderEmail(account.Email));
        bool passwordConfirmed = false;
        if (needsOwner && !string.IsNullOrEmpty(req.CurrentPassword))
        {
            if (passwordHasher.VerifyHashedPassword(account, account.PasswordHash, req.CurrentPassword) == PasswordVerificationResult.Failed)
                return new(false, "Mật khẩu hiện tại chưa đúng.");
            passwordConfirmed = true;
        }
        if (needsOwner && !passwordConfirmed)
        {
            if (string.IsNullOrWhiteSpace(req.ConfirmOtp))
                return new(false, "Nhập mật khẩu hiện tại hoặc mã gửi tới email hiện tại để xác nhận.");
            if (!CanReceiveMail(account.Email))
                return new(false, NoMailboxMessage);
        }
        if (checkCodes(new(needsOwner && !passwordConfirmed ? account.Email : null, emailChanged ? email : null)) is { } codeError)
            return new(false, codeError);

        if (emailChanged)
            account.EmailVerifiedAtUtc = DateTime.UtcNow;
        if (emailChanged || account.Phone != phone || passwordChanged)
            account.CredentialVersion++;
        account.Member.BirthDate ??= req.BirthDate;

        account.DisplayName = name;
        account.Email = email;
        account.Phone = phone;
        // Tài khoản Google/Facebook được nhận ra bằng email lưu ở LoginName, nên giữ nguyên để lần sau vẫn vào đúng hồ sơ
        if (!account.LoginName.Contains('@'))
            account.LoginName = phone;
        if (passwordChanged)
        {
            account.PasswordHash = passwordHasher.HashPassword(account, newPass);
        }

        account.Member.FullName = name;
        account.Member.Email = email;
        account.Member.Phone = phone;

        await db.SaveChangesAsync(ct);
        return new(true, null, MapUser(account, account.Member));
    }

    public async Task<CustomerAuthResult<CustomerRedeemResultDto>> RedeemPointsAsync(
        int userAccountId,
        CustomerRedeemRequest req,
        CancellationToken ct = default)
    {
        string code = (req.RewardCode ?? string.Empty).Trim();
        int? memberId = await db.Members.AsNoTracking()
            .Where(m => m.UserAccountId == userAccountId)
            .Select(m => (int?)m.MemberId)
            .SingleOrDefaultAsync(ct);
        if (memberId is null)
            return new(false, "Không tìm thấy hồ sơ hội viên.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{memberId.Value}", ct);

            var member = await db.Members
                .FirstOrDefaultAsync(m => m.MemberId == memberId.Value, ct);

            if (member is null)
                return new(false, "Không tìm thấy hồ sơ hội viên.");
            if (!member.IsActive)
                return new(false, InactiveMemberMessage);

            var reward = (await CustomerRewards.CatalogAsync(db, rewardOptions, ct))
                .FirstOrDefault(item => item.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
            if (reward is null)
                return new(false, "Phần quà đổi điểm không hợp lệ hoặc đã ngừng áp dụng.");
            if (reward.UnavailableReason is not null)
                return new(false, $"Chưa đổi được \"{reward.Title}\": {reward.UnavailableReason.ToLowerInvariant()}.");
            if (req.ExpectedCost is { } expected && expected != reward.Cost)
                return new(false, $"Số điểm đổi \"{reward.Title}\" vừa đổi thành {reward.Cost}. Hãy tải lại trang để xem mức mới.");

            long available = await LoyaltyReservations.AvailablePointsAsync(db, member, null, ct);
            if (available < reward.Cost)
                return new(false, $"Bạn cần {reward.Cost} điểm để đổi \"{reward.Title}\". Hiện có {available} điểm khả dụng.");

            string voucher = $"SL-{Guid.NewGuid():N}"[..19].ToUpperInvariant();

            db.CustomerVouchers.Add(new CustomerVoucher
            {
                Code = voucher, MemberId = member.MemberId, RewardCode = reward.Code
            });

            db.PointTransactions.Add(new PointTransaction
            {
                MemberId = member.MemberId,
                EntryType = "Redeem",
                TierPointsDelta = 0,
                SpendablePointsDelta = -reward.Cost,
                Note = $"Đổi quà: {reward.Title} (Mã {voucher})",
                CreatedByUserId = userAccountId,
                CreatedAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync(ct);
            await db.Entry(member).ReloadAsync(ct);
            await tx.CommitAsync(ct);

            return new(true, null, new CustomerRedeemResultDto(
                member.SpendablePoints,
                voucher,
                $"Đổi thành công \"{reward.Title}\"! Mã {voucher} nằm trong Ưu đãi của tôi, chỉ dùng khi đặt vé trên web."));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<string> GenerateUniqueMemberCodeAsync(CancellationToken ct)
    {
        for (int i = 0; i < 10; i++)
        {
            string code = $"SL-{Random.Shared.Next(100000, 999999)}";
            if (!await db.Members.AsNoTracking().AnyAsync(m => m.MemberCode == code, ct))
                return code;
        }
        return $"SL-{DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 1000000:D6}";
    }

    private IQueryable<Member> MatchingMembers(string email, string phone) =>
        db.Members.Where(m => m.Email == email || (phone != "" && m.Phone == phone));

    private static bool CanLink(IReadOnlyList<Member> matches, string email, string phone) =>
        matches.Count == 1 && matches[0].IsActive && matches[0].UserAccountId is null &&
        matches[0].Phone == phone && string.Equals(matches[0].Email, email, StringComparison.OrdinalIgnoreCase);

    internal static bool IsBirthDateValid(DateOnly? date)
    {
        var today = DateOnly.FromDateTime(ToLocal(DateTime.UtcNow).DateTime);
        return date is null || (date <= today && date >= today.AddYears(-120));
    }

    private static string CleanPhone(string? raw) =>
        Regex.Replace(raw ?? string.Empty, @"[\s.\-]", string.Empty);

    private static DateTimeOffset ToLocal(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);

    private static CustomerUserDto MapUser(UserAccount account, Member member) => new(
        account.UserAccountId,
        member.MemberId,
        member.MemberCode,
        member.FullName,
        member.Phone,
        member.Email ?? account.Email ?? string.Empty,
        member.TierCode,
        member.TierPoints,
        member.SpendablePoints,
        ToLocal(member.JoinedAtUtc).ToString("dd/MM/yyyy"),
        member.BirthDate, account.CredentialVersion, member.IsActive);
}
