using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;
using TT.Persistence.Services;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc.Razor;
using TT.Persistence.DependencyResolvers;
using TT.InnerInfrastructure.DependencyResolvers;
using TT.Application.DependencyResolvers;
using TT.Persistence.Identity;
using TT.UI.Services;
using TT.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using FluentValidation.AspNetCore;
using TT.Validator.DependencyResolvers;
using TT.UI.Filters;
using TT.OuterInfrastructure.DependencyResolvers;

// Ensure UTF-8 encoding
System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

// Set QuestPDF License
QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<SubscriptionCheckFilter>();
builder.Services.AddScoped<CanViewProfitFilter>();
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<SubscriptionCheckFilter>();
})
    .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix)
    .AddDataAnnotationsLocalization();
 
builder.Services.AddFluentValidationAutoValidation()
    .AddFluentValidationClientsideAdapters();

// Allow all Unicode characters in Razor HTML output (fixes Turkish character encoding)
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));
builder.Services.AddWebEncoders(options =>
{
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(UnicodeRanges.All);
});
    
// Persistent DataProtection for Docker
var keysDirectory = Path.Combine(builder.Environment.ContentRootPath, "keys");
if (!Directory.Exists(keysDirectory)) Directory.CreateDirectory(keysDirectory);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysDirectory))
    .SetApplicationName("TamirTown");

// Configure Upload Limits (50MB)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 52428800; // 50MB
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 52428800; // 50MB
});

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IDropdownCacheService, DropdownCacheService>();

// Localizer Service
// builder.Services.AddPortableObjectLocalization(options => options.ResourcesPath = "Resources");

// Configure Database
var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrEmpty(connectionString) || connectionString.Contains("REPLACE_WITH_USER_SECRETS"))
{
    // Fallback to TTDb if others are missing or placeholders
    var ttDb = builder.Configuration.GetConnectionString("TTDb");
    if (!string.IsNullOrEmpty(ttDb) && !ttDb.Contains("REPLACE_WITH_USER_SECRETS"))
    {
        connectionString = ttDb;
    }
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configure Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = true;
    options.SignIn.RequireConfirmedEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<TT.UI.Identity.TurkishIdentityErrorDescriber>()
.AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

// Configure Redis Caching
var redisHost = Environment.GetEnvironmentVariable("REDIS_HOST");
if (!string.IsNullOrEmpty(redisHost))
{
    var redisPassword = Environment.GetEnvironmentVariable("REDIS_PASSWORD");
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        var endpoint = redisHost.Contains(':') ? redisHost : $"{redisHost}:6379";
        options.Configuration = string.IsNullOrEmpty(redisPassword)
            ? endpoint
            : $"{endpoint},password={redisPassword}";
        options.InstanceName = "TamirTown_UI_";
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}

// Configure Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("login", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    // Global politikas�: IP ba��na dakikada 100 istek
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? httpContext.Request.Headers.Host.ToString(),
            factory: partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 100,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// Authentication cookie configuration
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Configure Services
builder.Services.AddRepositoryServices();
builder.Services.AddManagerServices(builder.Configuration);
builder.Services.AddMapperService();
builder.Services.AddAutoMapper(typeof(TT.UI.Mapping.DashboardMappingProfile).Assembly);
builder.Services.AddValidatorServices();

// Background Services are registered in AddRepositoryServices()

// Outer Infrastructure Services (Iyzico etc.)
builder.Services.AddOuterInfraServices(builder.Configuration);

// Configure Authorization Policies
builder.Services.AddSingleton<IAuthorizationPolicyProvider, TenantRolePolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, TenantRoleHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(RoleConstants.SuperAdminPolicy, policy => 
        policy.RequireRole(RoleConstants.SuperAdmin));
});

builder.Services.AddSignalR();
builder.Services.AddScoped<ISupportChatNotifier, TT.UI.Services.SignalRSupportChatNotifier>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// UTF-8 Encoding Middleware
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var contentType = context.Response.ContentType;
        if (string.IsNullOrEmpty(contentType) || (contentType.StartsWith("text/html") && !contentType.Contains("charset")))
        {
            context.Response.ContentType = "text/html; charset=utf-8";
        }
        return Task.CompletedTask;
    });
    await next();
});

// G�venlik Ba�l�klar� Middleware
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    // CSP � iyzico checkout form icin gerekli tum domainler dahil
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://unpkg.com https://*.iyzipay.com https://*.iyzico.com https://static.hotjar.com https://*.hotjar.com https://*.sentry.io https://*.ingest.sentry.io; " +
        "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://fonts.googleapis.com https://*.iyzipay.com https://cdn.iyzipay.com; " +
        "font-src 'self' https://cdnjs.cloudflare.com https://fonts.gstatic.com https://cdn.iyzipay.com https://*.iyzipay.com; " +
        "img-src 'self' data: blob: https://*.iyzipay.com https://*.iyzico.com; " +
        "media-src 'self' blob:; " +
        "connect-src 'self' blob: wss: ws: https://cdn.jsdelivr.net https://unpkg.com https://*.iyzipay.com https://*.iyzico.com https://*.push.services.mozilla.com https://fcm.googleapis.com https://*.googleapis.com https://*.sentry.io https://*.ingest.sentry.io https://*.hotjar.com https://*.hotjar.io; " +
        "frame-src 'self' https://*.iyzipay.com https://*.iyzico.com; " +
        "worker-src 'self' blob:; " +
        "form-action 'self' https://*.iyzipay.com https://*.iyzico.com; " +
        "manifest-src 'self';";
    await next();
});  

// Localization middleware
var supportedCultures = new[] { "tr-TR", "en-US" };
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

app.UseRequestLocalization(localizationOptions);

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllerRoute(
name: "default",
pattern: "{controller=Landing}/{action=Index}/{id?}");

app.MapHub<TT.UI.Hubs.SupportChatHub>("/hubs/support-chat");

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    var migrationService = scope.ServiceProvider.GetRequiredService<IDatabaseMigrationService>();
    await migrationService.InitializeAsync();
}

app.Run();
