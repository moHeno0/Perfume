using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Perfume.Application.Abstractions;
using Perfume.Application.Catalog;
using Perfume.Application.Orders;
using Perfume.Application.Wishlist;
using Perfume.Infrastructure.Email;
using Perfume.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Perfume.Application.Payments;
using Perfume.Infrastructure.Media;
using Perfume.Infrastructure.Payments;
using Perfume.Infrastructure.Persistence;
using Perfume.Infrastructure.Persistence.Queries;
using Perfume.Infrastructure.Persistence.Repositories;

namespace Perfume.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.EnableRetryOnFailure()));

        services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;

                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-Perfume.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
        });

        // A changed password or removed role takes effect within 5 minutes (default is 30).
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(5));

        // OWASP-recommended work factor for PBKDF2-HMAC-SHA512. Existing hashes upgrade on next sign-in.
        services.Configure<PasswordHasherOptions>(options =>
            options.IterationCount = 210_000);

        // E-mail confirmation and password-reset links stay valid for 3 hours (default is 1 day).
        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = TimeSpan.FromHours(3));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IPerfumeRepository, PerfumeRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IBrandRepository, BrandRepository>();
        services.AddScoped<IPerfumeQueries, PerfumeQueries>();
        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IAdminCatalogQueries, AdminCatalogQueries>();
        services.AddScoped<IWishlistRepository, WishlistRepository>();
        services.AddScoped<IWishlistQueries, WishlistQueries>();
        services.AddSingleton<IImageStorage, LocalImageStorage>();

        // E-mail: "Log" mode prints messages to the console (development); "Smtp" delivers them.
        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        if (string.Equals(configuration["Email:Mode"], "Smtp", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IEmailTransport, SmtpEmailTransport>();
        else
            services.AddSingleton<IEmailTransport, LogEmailTransport>();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailService, QueuedEmailService>();
        services.AddHostedService<EmailDispatcher>();

        // Online payments (Paymob). Mode: Off (default) | Demo (development only) | Sandbox | Live.
        services.AddOptions<PaymobOptions>()
            .Bind(configuration.GetSection("Paymob"))
            .Validate(o =>
                (!string.Equals(o.Mode, "Live", StringComparison.OrdinalIgnoreCase) && !string.Equals(o.Mode, "Sandbox", StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(o.SecretKey) &&
                 !string.IsNullOrWhiteSpace(o.PublicKey) &&
                 !string.IsNullOrWhiteSpace(o.HmacSecret) &&
                 o.IntegrationIds.Length > 0),
                "Paymob:Mode is Live or Sandbox, so Paymob:SecretKey, PublicKey, HmacSecret and IntegrationIds are required.")
            .ValidateOnStart();

        var paymobMode = configuration["Paymob:Mode"] ?? "Off";
        if (string.Equals(paymobMode, "Live", StringComparison.OrdinalIgnoreCase) || string.Equals(paymobMode, "Sandbox", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IPaymentGateway, PaymobGateway>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<PaymobOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(20);
            });
        }
        else if (string.Equals(paymobMode, "Demo", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IPaymentGateway, DemoPaymentGateway>();
        }
        else
        {
            services.AddSingleton<IPaymentGateway, DisabledPaymentGateway>();
        }

        return services;
    }
}
