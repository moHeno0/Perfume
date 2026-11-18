using Perfume.Application.Payments;

namespace Perfume.Infrastructure.Payments;

/// <summary>
/// Development-only stand-in for Paymob to simulate payment flow.
/// </summary>
internal sealed class DemoPaymentGateway : IPaymentGateway
{
    public bool IsEnabled => true;

    public Task<PaymentStartResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default) =>
        Task.FromResult(new PaymentStartResult("DEMO-" + request.OrderNumber, "/payments/demo/" + request.OrderNumber));

    public CallbackParseResult ParseWebhook(string body, string? signature) =>
        new(CallbackParseStatus.Invalid);

    public CallbackParseResult ParseRedirect(IReadOnlyDictionary<string, string> query) =>
        new(CallbackParseStatus.Invalid);
}
