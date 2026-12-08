using System.Security.Claims;
using System.Threading.RateLimiting;
using Cinema.BLL.Services;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Web.Authorization;
using Cinema.Web.Controllers;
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
            builder.Services.AddScoped<CustomerBookingService>();
            builder.Services.AddScoped<CustomerTicketLookupService>();
            builder.Services.AddScoped<CustomerAiAssistantService>();
            builder.Services.AddScoped<PosCheckInService>();
            builder.Services.AddScoped<PosMemberService>();
            builder.Services.AddScoped<PosSeatHoldService>();
            builder.Services.AddScoped<PosConcessionService>();
            builder.Services.AddScoped<PosCheckoutService>();
            builder.Services.AddScoped<PosOrderService>();
            builder.Services.AddScoped<PosShiftService>();
            builder.Services.AddSingleton<VnpaySandbox>();
            builder.Services.AddSingleton(new PosDemoQrOptions(demoEnabled, demoLanPort, demoPublicUrl));
            builder.Services.AddSingleton(new PasswordResetOtpKey(builder.Configuration["PasswordReset:OtpKey"]));
            builder.Services.AddScoped<InternalPasswordResetService>();
            builder.Services.AddSingleton<PasswordResetEmailSender>();
            builder.Services.AddSingleton<CustomerOtpStore>();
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
                                options.SlidingExpiration = false;

                                options.Events.OnValidatePrincipal = async context =>
                                {
                                    var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
                                    var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                                    var version = context.Principal?.FindFirstValue(InternalAuth.CredentialVersionClaim);
                                    var auth = context.HttpContext.RequestServices
                                        .GetRequiredService<InternalAuthService>();

                                    if (int.TryParse(id, out var userId) && role is not null &&
                                        int.TryParse(version, out var credentialVersion) &&
                                        await auth.IsSessionValidAsync(
                                            userId, role, credentialVersion, context.HttpContext.RequestAborted))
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
            app.UseAuthentication();
            app.UseAuthorization();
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
