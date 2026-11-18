using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.FileProviders;
using Perfume.Application.Cart;
using Perfume.Application.Catalog;
using Perfume.Application.Orders;
using Perfume.Application.Payments;
using Perfume.Application.Wishlist;
using Perfume.Infrastructure;
using Perfume.Infrastructure.Identity;
using Perfume.Infrastructure.Media;
using Perfume.Infrastructure.Persistence;
using Perfume.Web.Features.Cart;
using Perfume.Web.Features.Payments;
using Perfume.Web.Features.Wishlist;
using Perfume.Web.Security;

var builder = WebApplication.CreateBuilder(args);

// ---------- Kestrel hardening ----------
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;                                   // don't advertise the server software
    options.Limits.MaxRequestBodySize = 2 * 1024 * 1024;              // normal forms; image upload raises it per action
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);  // slow-loris protection
});

// ---------- Reverse proxy support (off by default) ----------
// Turn on only when the site runs behind a proxy/load balancer, and list the proxy IPs, otherwise
// attackers could fake their IP address and bypass rate limiting.
var useForwardedHeaders = builder.Configuration.GetValue<bool>("Security:UseForwardedHeaders");
if (useForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;

        var proxies = builder.Configuration.GetSection("Security:KnownProxies").Get<string[]>() ?? Array.Empty<string>();
        foreach (var proxy in proxies)
            options.KnownProxies.Add(IPAddress.Parse(proxy));
    });
}

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
});

builder.Services
    .AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    })
    .AddRazorOptions(options =>
    {
        // Feature Folders: /Features/{Controller}/Views/{View}.cshtml
        options.ViewLocationFormats.Add("/Features/{1}/Views/{0}.cshtml");
        options.ViewLocationFormats.Add("/Features/Shared/{0}.cshtml");
    });

// ---------- Cookies: __Host- prefix = Secure + Path=/ + no Domain, enforced by the browser ----------
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-Perfume.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.Configure<CookieTempDataProviderOptions>(options =>
{
    options.Cookie.Name = "__Host-Perfume.TempData";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddInfrastructure(builder.Configuration);

// Cart (session-based). In production replace the in-memory cache with SQL Server / Redis.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "__Host-Perfume.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(2);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICartStore, SessionCartStore>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<OrderManagementService>();
builder.Services.AddScoped<CatalogManagementService>();
builder.Services.AddScoped<ProductImageService>();
builder.Services.AddScoped<WishlistService>();
builder.Services.AddScoped<WishlistContext>();

// Online payments
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<PaymentStarter>();
builder.Services.AddHostedService<UnpaidOrderExpiryService>();

builder.Services.AddAuthorization(options =>
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(IdentitySeeder.AdminRole)));

builder.Services.AddSingleton<AbsoluteUrlBuilder>();

// Rate limits are partitioned: one visitor hitting the limit never blocks everyone else.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Safety net for every request: stops floods from a single address.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1200,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.AddPolicy("checkout", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.Identity?.Name
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.AddPolicy("wishlist", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.Identity?.Name
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Payment notifications come from the provider's servers, not from customers.
    options.AddPolicy("webhook", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var app = builder.Build();

if (useForwardedHeaders)
    app.UseForwardedHeaders();

// Fail fast in production if e-mail links could be built from an untrusted Host header.
if (!app.Environment.IsDevelopment())
    _ = app.Services.GetRequiredService<AbsoluteUrlBuilder>();

// The fake test gateway must never run outside development.
if (!app.Environment.IsDevelopment() &&
    string.Equals(app.Configuration["Paymob:Mode"], "Demo", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("Paymob:Mode=Demo is for development only. Use Off or Live.");
}

await IdentitySeeder.SeedAdminAsync(app.Services, app.Configuration);

if (app.Environment.IsDevelopment())
{
    await DbSeeder.SeedAsync(app.Services);
}
else
{
    app.UseExceptionHandler("/Home/Error");   // never show stack traces to visitors
    app.UseHsts();
}

// Friendly pages for 404 / 429 / etc. instead of blank framework responses.
app.UseStatusCodePagesWithReExecute("/status/{0}");

var supportedCultures = new[] { "en", "ar" };
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("en")
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures));

app.UseSecurityHeaders();
app.UseHttpsRedirection();

// Uploaded product images live outside wwwroot and are exposed only under /media.
var mediaRoot = MediaRoot.Resolve(app.Configuration, app.Environment);
Directory.CreateDirectory(mediaRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(mediaRoot),
    RequestPath = "/media",
    OnPrepareResponse = ctx =>
    {
        var headers = ctx.Context.Response.Headers;
        headers.CacheControl = "public,max-age=31536000,immutable";
        headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
    }
});

app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseRateLimiter();      // after authentication so "checkout" can partition by user
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
