using System.Security.Claims;
using System.Threading.RateLimiting;
using Cinema.BLL.Services;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Cinema.Web.Controllers;
using Cinema.Web.ApiControllers;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
namespace Cinema.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            bool demoEnabled = builder.Environment.IsDevelopment() &&
                builder.Configuration.GetValue<bool>("PosDemoQr:Enabled");
            int? demoLanPort = demoEnabled ? builder.Configuration.GetValue<int?>("PosDemoQr:LanPort") : null;
            Uri? demoPublicUrl = Uri.TryCreate(builder.Configuration["PosDemoQr:PublicUrl"],
                UriKind.Absolute, out var configuredUrl) && configuredUrl.Scheme is "http" or "https"
                ? configuredUrl : null;

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddScoped<PosShowtimeService>();
            builder.Services.AddScoped<CustomerMovieService>();
            builder.Services.AddHttpClient();
            builder.Services.AddScoped<CustomerAuthService>();
            builder.Services.AddScoped<CustomerSettingsService>();
            builder.Services.AddScoped<CustomerPricingService>();
            builder.Services.AddScoped<CustomerBookingService>();
            builder.Services.AddScoped<WebPaymentService>();
            builder.Services.AddScoped<VnpayReconciliationService>();
            builder.Services.AddScoped<CustomerTicketLookupService>();
            builder.Services.AddScoped<CustomerAiAssistantService>();
            builder.Services.AddScoped<PosCheckInService>();
            builder.Services.AddScoped<PosMemberService>();
            builder.Services.AddScoped<PosSeatHoldService>();
            builder.Services.AddScoped<PosConcessionService>();
            builder.Services.AddScoped<PosCheckoutService>();
            builder.Services.AddScoped<PosOrderService>();
            builder.Services.AddScoped<PosShiftService>();
            builder.Services.AddScoped<PosAiAssistantService>();

            // Quản lý: Repository (DAL) + Service (BLL) cho Dashboard, phim/phòng, lịch chiếu, F&B, thành viên.
            builder.Services.AddScoped<ReportRepository>();
            builder.Services.AddScoped<MovieRepository>();
            builder.Services.AddScoped<AuditoriumRepository>();
            builder.Services.AddScoped<ShowtimeRepository>();
            builder.Services.AddScoped<ProductRepository>();
            builder.Services.AddScoped<MemberLoyaltyRepository>();
            builder.Services.AddScoped<ReportService>();
            builder.Services.AddScoped<MovieService>();
            builder.Services.AddScoped<AuditoriumService>();
            builder.Services.AddScoped<ShowtimeService>();
            builder.Services.AddScoped<InventoryService>();
            builder.Services.AddScoped<MembershipService>();
            builder.Services.AddScoped<AdminConsoleService>();
            builder.Services.AddHostedService<ManagerPermissionBootstrap>();
            builder.Services.AddHostedService<AdminSchemaBootstrap>();
            builder.Services.AddScoped<ShiftOptionsService>();
            builder.Services.AddSingleton<BrandingStore>();
            builder.Services.AddScoped<AdminCatalogService>();
            builder.Services.AddScoped<AdminSystemService>();
            builder.Services.AddScoped<AdminSystemStatusService>();
            // Nhật ký lỗi cho màn hình Admin: mọi log Warning trở lên (kể cả ngoại lệ toàn cục) vào App_Data/logs.
            var adminErrorLog = new AdminErrorLogStore(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "logs"));
            builder.Services.AddSingleton(adminErrorLog);
            builder.Services.AddHttpContextAccessor();
            builder.Logging.AddProvider(new AdminErrorLogProvider(adminErrorLog, new HttpContextAccessor()));
            builder.Services.AddSingleton(builder.Configuration.GetSection("Loyalty").Get<LoyaltyRewardOptions>()
                ?? new LoyaltyRewardOptions());
            builder.Services.AddSingleton<VnpaySandbox>();
            builder.Services.AddSingleton(new PosDemoQrOptions(demoEnabled, demoLanPort, demoPublicUrl));
            builder.Services.AddSingleton(new PasswordResetOtpKey(builder.Configuration["PasswordReset:OtpKey"]));
            builder.Services.AddScoped<InternalPasswordResetService>();
            builder.Services.AddSingleton<PasswordResetEmailSender>();
            builder.Services.AddSingleton<CustomerOtpStore>();
            builder.Services.AddSingleton<CustomerEmailOtpSender>();
            builder.Services.AddScoped<TicketMailService>();
            builder.Services.AddSingleton<TicketMailQueue>();
            builder.Services.AddSingleton<ITicketMailQueue>(services => services.GetRequiredService<TicketMailQueue>());
            builder.Services.AddHostedService(services => services.GetRequiredService<TicketMailQueue>());
            builder.Services.AddSingleton<CustomerCommunityStore>();
            builder.Services.AddSingleton<IMovieReviewSource>(services => services.GetRequiredService<CustomerCommunityStore>());
            builder.Services.AddScoped<MovieReviewService>();
            builder.Services.AddSingleton<InternalPasswordResetQueue>();
            builder.Services.AddHostedService(services => services.GetRequiredService<InternalPasswordResetQueue>());
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(InternalPasswordResetController.RateLimitPolicy, context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 20,
                            Window = TimeSpan.FromMinutes(1)
                        }));
                options.AddPolicy(InternalAuthController.LoginRateLimitPolicy, context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1)
                        }));
                options.AddPolicy(CustomerAuth.AuthRateLimitPolicy, context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 20,
                            Window = TimeSpan.FromMinutes(1)
                        }));
            });
            builder.Services.AddDbContext<CinemaDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("CinemaManagement")
                    ?? throw new InvalidOperationException(
                        "Thiếu ConnectionStrings:CinemaManagement.")));

                        builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
                        builder.Services.AddScoped<InternalAuthService>();

                        builder.Services.AddAuthentication()
                            .AddCookie(InternalAuth.Scheme, options =>
                            {
                                options.Cookie.Name = "Cinema.InternalDesktop";
                                options.Cookie.Path = "/api/internal";
                                options.Cookie.HttpOnly = true;
                                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                                options.Cookie.SameSite = SameSiteMode.Strict;
                                options.ExpireTimeSpan = TimeSpan.FromHours(1);
                                options.SlidingExpiration = true;
                                // Phiên hết hạn sau 1 giờ không thao tác. Yêu cầu tự làm mới không gia hạn phiên.
                                options.Events.OnCheckSlidingExpiration = context =>
                                {
                                    context.ShouldRenew = context.ElapsedTime > TimeSpan.FromMinutes(5) &&
                                        !context.Request.Headers.ContainsKey(InternalSession.BackgroundHeader);
                                    return Task.CompletedTask;
                                };
                                options.Events.OnRedirectToLogin = context =>
                                {
                                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                                    return Task.CompletedTask;
                                };
                                options.Events.OnRedirectToAccessDenied = context =>
                                {
                                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                                    return Task.CompletedTask;
                                };

                                options.Events.OnValidatePrincipal = async context =>
                                {
                                    var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
                                    var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                                    var version = context.Principal?.FindFirstValue(InternalAuth.CredentialVersionClaim);
                                    var auth = context.HttpContext.RequestServices
                                        .GetRequiredService<InternalAuthService>();

                                    bool mustChange = context.Principal?.FindFirstValue(InternalAuth.MustChangePasswordClaim) == "1";
                                    bool onlyChangingPassword = context.HttpContext.Request.Path.StartsWithSegments("/api/internal/auth/change-password");
                                    if (mustChange && !onlyChangingPassword)
                                    {
                                        context.RejectPrincipal();
                                        await context.HttpContext.SignOutAsync(InternalAuth.Scheme);
                                        return;
                                    }
                                    if (int.TryParse(id, out var userId) && role is not null &&
                                        int.TryParse(version, out var credentialVersion) &&
                                        await auth.IsSessionValidAsync(
                                            userId, role, credentialVersion, context.HttpContext.RequestAborted, mustChange))
                                    {
                                        return;
                                    }

                                    context.RejectPrincipal();
                                    await context.HttpContext.SignOutAsync(InternalAuth.Scheme);
                                };
                            })
                            .AddCookie(CustomerAuth.Scheme, options =>
                            {
                                options.Cookie.Name = "Cinema.CustomerWeb";
                                options.Cookie.HttpOnly = true;
                                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                                options.Cookie.SameSite = SameSiteMode.Lax;
                                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                                options.SlidingExpiration = true;
                                options.LoginPath = "/Account/Login";
                                options.Events.OnValidatePrincipal = async context =>
                                {
                                    var principal = context.Principal;
                                    var auth = context.HttpContext.RequestServices.GetRequiredService<CustomerAuthService>();
                                    if (int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
                                        int.TryParse(principal?.FindFirstValue(CustomerAuth.CredentialVersionClaim), out var version) &&
                                        await auth.IsSessionValidAsync(id, version, context.HttpContext.RequestAborted))
                                        return;

                                    context.RejectPrincipal();
                                    await context.HttpContext.SignOutAsync(CustomerAuth.Scheme);
                                };
                                options.Events.OnRedirectToLogin = context =>
                                {
                                    if (context.Request.Path.StartsWithSegments("/api/customer"))
                                    {
                                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                                        return Task.CompletedTask;
                                    }
                                    context.Response.Redirect(context.RedirectUri);
                                    return Task.CompletedTask;
                                };
                            });

                        builder.Services.AddAuthorization(options =>
                        {
                            options.AddPolicy(InternalAuth.Policy, policy =>
                            {
                                policy.AddAuthenticationSchemes(InternalAuth.Scheme);
                                policy.RequireAuthenticatedUser();
                                policy.RequireRole("Employee", "Manager", "Admin");
                            });
                            options.AddPolicy(CustomerAuth.Policy, policy =>
                            {
                                policy.AddAuthenticationSchemes(CustomerAuth.Scheme);
                                policy.RequireAuthenticatedUser();
                                policy.RequireRole("Customer");
                            });
                        });
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            if (demoLanPort is int lanPort)
            {
                app.Use(async (context, next) =>
                {
                    if (context.Connection.LocalPort == lanPort && !context.Request.Path.StartsWithSegments("/demo/pay"))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }

                    await next(context);
                });
                app.UseWhen(context => context.Connection.LocalPort != lanPort,
                    branch => branch.UseHttpsRedirection());
            }
            else
            {
                app.UseHttpsRedirection();
            }
            app.UseRouting();
            app.UseRateLimiter();
            app.Use(async (context, next) =>
            {
                try
                {
                    context.RequestAborted.ThrowIfCancellationRequested();
                    await next(context);
                }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
                {
                    // The client abandoned the request, including during a permission lookup.
                    if (!context.Response.HasStarted)
                        context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
                }
            });
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseMiddleware<ManagerPermissionMiddleware>();
            app.UseMiddleware<EmployeePermissionMiddleware>();
            app.MapControllers();
            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
