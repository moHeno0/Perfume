namespace Perfume.Web.Security;

/// <summary>
/// Builds absolute links for e-mails. In production the base address comes from configuration
/// ("Site:BaseUrl"), never from the request's Host header, so an attacker cannot make the site send
/// password-reset links that point to their own domain.
/// </summary>
public sealed class AbsoluteUrlBuilder
{
    private readonly string? _baseUrl;
    private readonly IHttpContextAccessor _http;

    public AbsoluteUrlBuilder(IConfiguration configuration, IWebHostEnvironment environment, IHttpContextAccessor http)
    {
        _http = http;
        _baseUrl = configuration["Site:BaseUrl"]?.Trim().TrimEnd('/');

        if (string.IsNullOrEmpty(_baseUrl))
        {
            _baseUrl = null;

            if (!environment.IsDevelopment())
                throw new InvalidOperationException(
                    "Site:BaseUrl must be configured (for example https://yourdomain.com) so e-mail links cannot be poisoned through the Host header.");
        }
    }

    /// <summary>True when a fixed public address is configured (needed for webhooks from outside).</summary>
    public bool HasConfiguredBaseUrl => _baseUrl is not null;

    public string Build(string pathAndQuery)
    {
        if (_baseUrl is not null)
            return _baseUrl + pathAndQuery;

        var request = _http.HttpContext!.Request;
        return $"{request.Scheme}://{request.Host}{pathAndQuery}";
    }
}
