using Perfume.Application.Payments;
using Perfume.Web.Security;

namespace Perfume.Web.Features.Payments;

/// <summary>Starts an online payment: builds the return/webhook addresses and asks the payment service.</summary>
public sealed class PaymentStarter
{
    public const string ReturnPath = "/payments/paymob/return";
    public const string WebhookPath = "/payments/paymob/webhook";

    private readonly PaymentService _payments;
    private readonly AbsoluteUrlBuilder _urls;

    public PaymentStarter(PaymentService payments, AbsoluteUrlBuilder urls)
    {
        _payments = payments;
        _urls = urls;
    }

    public Task<StartPaymentResult> StartAsync(
        string orderNumber, Guid userId, string customerEmail, CancellationToken ct)
    {
        var returnUrl = _urls.Build(ReturnPath);

        // Only a publicly reachable site can receive webhooks; the customer's return still works on localhost.
        var webhookUrl = _urls.HasConfiguredBaseUrl ? _urls.Build(WebhookPath) : null;

        return _payments.StartAsync(orderNumber, userId, new StartPaymentContext(customerEmail, returnUrl, webhookUrl), ct);
    }
}
