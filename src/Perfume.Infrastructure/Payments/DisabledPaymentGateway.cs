using Perfume.Application.Payments;

namespace Perfume.Infrastructure.Payments;

internal sealed class DisabledPaymentGateway : IPaymentGateway
{
    public bool IsEnabled => false;

    public Task<PaymentStartResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default) =>
        throw new PaymentGatewayException("Online payments are turned off.");

    public CallbackParseResult ParseWebhook(string body, string? signature) =>
        new(CallbackParseStatus.Invalid);

    public CallbackParseResult ParseRedirect(IReadOnlyDictionary<string, string> query) =>
        new(CallbackParseStatus.Invalid);
}
