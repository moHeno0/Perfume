namespace Perfume.Application.Payments;

public sealed record PaymentRequestItem(string Name, long UnitAmountCents, int Quantity);

public sealed record PaymentRequest(
    string OrderNumber,
    long AmountCents,
    string Currency,
    string CustomerFirstName,
    string CustomerLastName,
    string CustomerEmail,
    string CustomerPhone,
    IReadOnlyList<PaymentRequestItem> Items,
    string ReturnUrl,
    string? WebhookUrl);

public sealed record PaymentStartResult(string ProviderOrderId, string RedirectUrl);

/// <summary>A payment result that has already passed signature verification.</summary>
public sealed record PaymentCallbackResult(
    string ProviderOrderId,
    string MerchantReference,
    string TransactionId,
    long AmountCents,
    string Currency,
    bool Success,
    bool Pending,
    bool Voided,
    bool Refunded);

public enum CallbackParseStatus
{
    /// <summary>Bad or missing signature, or a malformed message.</summary>
    Invalid,

    /// <summary>Authentic or harmless, but not a payment result (nothing to do).</summary>
    Ignored,

    Valid
}

public sealed record CallbackParseResult(CallbackParseStatus Status, PaymentCallbackResult? Callback = null);

public sealed class PaymentGatewayException : Exception
{
    public PaymentGatewayException(string message, Exception? inner = null) : base(message, inner) { }
}
