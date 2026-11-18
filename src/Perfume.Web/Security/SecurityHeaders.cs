using Microsoft.Net.Http.Headers;

namespace Perfume.Web.Security;

public static class SecurityHeadersExtensions
{
    /// <summary>
    /// Adds the browser-side protections: Content-Security-Policy, clickjacking, MIME sniffing,
    /// cross-origin isolation headers, and no-store caching of signed-in HTML pages.
    /// In Development the CSP runs in report-only mode (violations show in the browser console) so
    /// dev tooling is not blocked; set "Security:EnforceCspInDevelopment" to true to test enforcement.
    /// </summary>
    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        var isDevelopment = app.Environment.IsDevelopment();
        var enforce = !isDevelopment || app.Configuration.GetValue<bool>("Security:EnforceCspInDevelopment");

        var cspHeaderName = enforce ? "Content-Security-Policy" : "Content-Security-Policy-Report-Only";

        // The payment form posts to our server and then redirects to Paymob's hosted checkout page;
        // browsers apply form-action to that redirect, so the Paymob origin must be allowed (Live mode only).
        var formAction = "'self'";
        if (string.Equals(app.Configuration["Paymob:Mode"], "Live", StringComparison.OrdinalIgnoreCase))
        {
            var paymobBase = app.Configuration["Paymob:BaseUrl"] ?? "https://accept.paymob.com";
            formAction += " " + new Uri(paymobBase).GetLeftPart(UriPartial.Authority);
        }

        var csp = BuildContentSecurityPolicy(upgradeInsecureRequests: !isDevelopment, formAction);

        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;

            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), usb=(), payment=(self)";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";
            headers[cspHeaderName] = csp;

            // Signed-in pages (orders, addresses, admin) must not be kept by the browser cache or back button.
            context.Response.OnStarting(() =>
            {
                var response = context.Response;

                if (context.User.Identity?.IsAuthenticated == true &&
                    !response.Headers.ContainsKey(HeaderNames.CacheControl) &&
                    response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
                {
                    response.Headers[HeaderNames.CacheControl] = "no-store";
                }

                return Task.CompletedTask;
            });

            await next();
        });

        return app;
    }

    private static string BuildContentSecurityPolicy(bool upgradeInsecureRequests, string formAction)
    {
        var directives = new List<string>
        {
            "default-src 'self'",
            "base-uri 'self'",
            "object-src 'none'",
            "frame-ancestors 'none'",
            $"form-action {formAction}",

            // All our scripts are external same-origin files (no inline scripts, no eval).
            "script-src 'self'",

            // Google Fonts stylesheet; inline style="" attributes are allowed (CSS variables on cards).
            "style-src 'self'",
            "style-src-elem 'self' https://fonts.googleapis.com",
            "style-src-attr 'unsafe-inline'",
            "font-src 'self' https://fonts.gstatic.com",

            "img-src 'self' data: blob:",
            "connect-src 'self'",
            "worker-src 'none'",
            "manifest-src 'self'"
        };

        if (upgradeInsecureRequests)
            directives.Add("upgrade-insecure-requests");

        return string.Join("; ", directives);
    }
}
