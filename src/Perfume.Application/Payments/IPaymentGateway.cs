namespace Perfume.Application.Payments;

public interface IPaymentGateway
{
    /// <summary>False when online payments are switched off in configuration.</summary>
    bool IsEnabled { get; }

    Task<PaymentStartResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default);

    /// <summary>Verifies the signature of a server-to-server notification.</summary>
    CallbackParseResult ParseWebhook(string body, string? signature);

    /// <summary>Verifies the signature of the parameters the customer's browser comes back with.</summary>
    CallbackParseResult ParseRedirect(IReadOnlyDictionary<string, string> query);
}
