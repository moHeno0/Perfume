namespace Perfume.Infrastructure.Payments;

public sealed class PaymobOptions
{
    /// <summary>"Off" (default), "Fake" (development only), "Sandbox" or "Live".</summary>
    public string Mode { get; set; } = "Off";

    public string BaseUrl { get; set; } = "https://accept.paymob.com";

    public string SecretKey { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string HmacSecret { get; set; } = string.Empty;

    /// <summary>Payment method (integration) ids from the Paymob dashboard, e.g. the card integration.</summary>
    public int[] IntegrationIds { get; set; } = Array.Empty<int>();
}
