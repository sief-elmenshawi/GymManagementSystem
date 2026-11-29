using GymManagement.BLL.MappingProfile;
using GymManagement.BLL.Service.Classes;
using GymManagement.BLL.Service.Interfaces;
using GymManagement.BLL.Services.Classes;
using GymManagement.BLL.Services.Interfaces;
using GymManagement.DAL.Data.DbContexts;
using GymManagement.DAL.Models;
using GymManagement.DAL.Repositories.Classes;
using GymManagement.DAL.Repositories.Interfaces;
using GymManagement.PL;
using GymManagement.Infrastructure.Email;
using GymManagement.Infrastructure.RateLimiting;
using GymManagement.Localization;

using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace GymManagementPL
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // AutoMapper 15+ logs a license warning in non-production environments.
            // Production reads the key from configuration or the AUTOMAPPER_LICENSE_KEY env var.
            if (builder.Environment.IsDevelopment())
            {
                builder.Logging.AddFilter("LuckyPennySoftware.AutoMapper.License", LogLevel.Error);
            }

            // Add services to the container.
            builder.Services.AddControllersWithViews(options =>
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

            var defaultCulture = builder.Configuration["Localization:DefaultCulture"] ?? "ar";
            if (!new[] { "ar", "en" }.Contains(defaultCulture)) defaultCulture = "ar";

            builder.Services.AddSingleton<LocalizationCatalog>();
            builder.Services.AddSingleton<IStringLocalizerFactory, JsonStringLocalizerFactory>();
            builder.Services.AddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>));
            builder.Services.Configure<RequestLocalizationOptions>(options =>
            {
                options.SetDefaultCulture(defaultCulture)
                    .AddSupportedCultures("ar", "en")
                    .AddSupportedUICultures("ar", "en");

                options.RequestCultureProviders.Clear();
                options.RequestCultureProviders.Add(new QueryStringRequestCultureProvider
                {
                    QueryStringKey = "culture",
                    UIQueryStringKey = "culture",
                });
                options.RequestCultureProviders.Add(new CookieRequestCultureProvider());
                options.RequestCultureProviders.Add(new AcceptLanguageHeaderRequestCultureProvider());
            });
            builder.Services.AddOptions<MvcOptions>()
                .Configure<LocalizationCatalog>((options, catalog) => options.Filters.Add(new LocalizationFilter(catalog)));

            builder.Services.AddAuthenticationRateLimiting(builder.Configuration);
            builder.Services.AddSingleton(TimeProvider.System);

            builder.Services.Configure<EmailOptions>(
                builder.Configuration.GetSection(EmailOptions.SectionName));
            builder.Services.Configure<AttachmentOptions>(
                builder.Configuration.GetSection(AttachmentOptions.SectionName));
            builder.Services.AddSingleton<DevelopmentMailbox>();
            builder.Services.AddSingleton<IEmailDeliveryMonitor, EmailDeliveryMonitor>();
            builder.Services.AddScoped<IAppEmailSender, AppEmailSender>();

            builder.Services.AddDbContext<GymDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
            });

            #region Repositories + UoW

            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
            builder.Services.AddScoped<IMemberRepository, MemberRepository>();
            builder.Services.AddScoped<ISessionRepository, SessionRepository>();
            builder.Services.AddScoped<IBookingRepository, BookingRepository>();

            #endregion

            #region Domain services


            builder.Services.AddScoped<IMemberService, MemberService>();
            builder.Services.AddScoped<ITrainerService, TrainerService>();
            builder.Services.AddScoped<IPlanService, PlanService>();
            builder.Services.AddScoped<ISessionService, SessionService>();
            builder.Services.AddScoped<IMembershipService, MembershipService>();
            builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
            builder.Services.AddScoped<IBookingService, BookingService>();
            builder.Services.AddScoped<IAttachmentService, AttachmentService>();


            #endregion

            var autoMapperLicenseKey = builder.Environment.IsDevelopment()
                ? AutoMapperLicense.ResolveKey(builder.Configuration)
                : AutoMapperLicense.RequireKey(builder.Configuration, builder.Environment.EnvironmentName);

            builder.Services.AddAutoMapper(cfg =>
            {
                // Development allows a missing key; non-development environments fail fast above.
                if (autoMapperLicenseKey is not null)
                {
                    cfg.LicenseKey = autoMapperLicenseKey;
                }

                cfg.AddProfile<MappingProfile>();
            });

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(Config =>
            {
                //Config.Password.RequiredLength = 6;
                //Config.Password.RequireLowercase = true;
                //Config.Password.RequireUppercase = true;
                Config.User.RequireUniqueEmail = true;
                Config.SignIn.RequireConfirmedAccount = true;
                Config.SignIn.RequireConfirmedEmail = true;
                Config.Lockout.MaxFailedAccessAttempts = 5;
                Config.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(2);

            })
            .AddEntityFrameworkStores<GymDbContext>()
            .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                // redirect unauthenticated users (401)
                options.LoginPath = "/Account/Login";
                // redirect forbidden users (403)
                options.AccessDeniedPath = "/Account/AccessDenied";
            });// Default Paths

            var httpsPort = HostingConfiguration.GetHttpsPort(builder.Configuration);
            if (httpsPort.HasValue)
            {
                builder.Services.Configure<HttpsRedirectionOptions>(options => options.HttpsPort = httpsPort.Value);
            }

            var app = builder.Build();

            app.UseRequestLocalization();

            if (!app.Environment.IsDevelopment())
            {
                HostingConfiguration.RequireExplicitAllowedHosts(builder.Configuration);
            }

            if (!app.Environment.IsDevelopment()
                && SeedCredentials.ResolvePassword(builder.Configuration) is null)
            {
                app.Logger.LogWarning(
                    "Seed admin password is not configured in {Environment} environment. " +
                    "Set {Variable} or {ConfigKey} to seed the default users; seeding will be skipped otherwise.",
                    app.Environment.EnvironmentName,
                    SeedCredentials.EnvironmentVariable,
                    SeedCredentials.ConfigurationKey);
            }

            await app.MigrateAndSeedDatabaseAsync();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Trust only configured proxies so X-Forwarded-For cannot spoof the
            // rate-limit partition key or the scheme used in confirmation links.
            app.UseForwardedHeaders(HostingConfiguration.GetForwardedHeadersOptions(builder.Configuration));

            // Only redirect when an HTTPS endpoint/port is actually configured.
            if (HostingConfiguration.ShouldUseHttpsRedirection(builder.Configuration))
            {
                app.UseHttpsRedirection();
            }

            // Arabic responses are translated after the endpoint has rendered its view.
            app.UseMiddleware<HtmlTranslationMiddleware>();

            app.UseRouting();
            // Endpoint-specific policies ([EnableRateLimiting]) require the limiter
            // to run after routing so the matched endpoint metadata is available.
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            // Development-only mailbox for confirmation/reset links. Never mapped in production.
            if (app.Environment.IsDevelopment())
            {
                app.MapGet("/dev-mailbox/{email}", (string email, DevelopmentMailbox mailbox) =>
                    Results.Ok(mailbox.GetByEmail(email)));
                app.MapDelete("/dev-mailbox", (DevelopmentMailbox mailbox) =>
                {
                    mailbox.Clear();
                    return Results.NoContent();
                });
            }

            // Explicit Home route replaces the old catch-all "{controller}/{id?}", which
            // silently sent URLs such as /Members/999 to MembersController.Index.
            app.MapControllerRoute(
                name: "home",
                pattern: "Home/{action=Index}/{id?}",
                defaults: new { controller = "Home" });
            app.MapControllerRoute(
                name: "dashboard",
                pattern: "Dashboard/{action=Index}/{id?}",
                defaults: new { controller = "Dashboard" });
            app.MapControllerRoute(
                name: "users",
                pattern: "Users/{action=Index}/{id?}",
                defaults: new { controller = "Users" });
            app.MapControllerRoute(
                name: "member",
                pattern: "Member/{action=Index}/{id?}",
                defaults: new { controller = "MemberPortal" });
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Account}/{action=Login}/{id?}");

            await app.RunAsync();
        }
    }
}