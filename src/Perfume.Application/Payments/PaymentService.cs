using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;
using Perfume.Domain.Enums;

namespace Perfume.Application.Payments;

public sealed record StartPaymentContext(string CustomerEmail, string ReturnUrl, string? WebhookUrl);

public enum StartPaymentOutcome
{
    Started,
    Disabled,
    NotFound,
    NotPayable,
    GatewayError,
    Conflict
}

public sealed record StartPaymentResult(StartPaymentOutcome Outcome, string? RedirectUrl = null)
{
    public bool Success => Outcome == StartPaymentOutcome.Started;
}

public enum PaymentOutcome
{
    Applied,
    AlreadyApplied,
    DuplicatePayment,
    Pending,
    Failed,
    NotFound,
    AmountMismatch,
    PaidAfterCancellation,
    Refunded,
    Conflict
}

public sealed record ApplyPaymentResult(PaymentOutcome Outcome, string? OrderNumber = null);

public sealed class PaymentService
{
    /// <summary>How long an unpaid online order keeps its stock reserved.</summary>
    public static readonly TimeSpan PaymentWindow = TimeSpan.FromMinutes(30);

    private readonly IOrderRepository _orders;
    private readonly IPaymentGateway _gateway;
    private readonly IUnitOfWork _unitOfWork;

    public PaymentService(IOrderRepository orders, IPaymentGateway gateway, IUnitOfWork unitOfWork)
    {
        _orders = orders;
        _gateway = gateway;
        _unitOfWork = unitOfWork;
    }

    public bool OnlineEnabled => _gateway.IsEnabled;

    public static long ToCents(decimal amount) =>
        (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    // ------------------------------------------------------------ start

    public async Task<StartPaymentResult> StartAsync(
        string orderNumber, Guid userId, StartPaymentContext context, CancellationToken ct = default)
    {
        if (!_gateway.IsEnabled)
            return new StartPaymentResult(StartPaymentOutcome.Disabled);

        var order = await _orders.GetByNumberForUserAsync(orderNumber, userId, ct);
        if (order is null)
            return new StartPaymentResult(StartPaymentOutcome.NotFound);

        if (!order.CanStartPayment(DateTime.UtcNow, PaymentWindow))
            return new StartPaymentResult(StartPaymentOutcome.NotPayable);

        var request = BuildRequest(order, context);

        PaymentStartResult started;
        try
        {
            started = await _gateway.CreatePaymentAsync(request, ct);
        }
        catch (PaymentGatewayException)
        {
            return new StartPaymentResult(StartPaymentOutcome.GatewayError);
        }

        try
        {
            order.AttachPaymentProviderOrder(started.ProviderOrderId);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            return new StartPaymentResult(StartPaymentOutcome.Conflict);
        }

        return new StartPaymentResult(StartPaymentOutcome.Started, started.RedirectUrl);
    }

    // ------------------------------------------------------------ result (webhook or customer return)

    public async Task<ApplyPaymentResult> ApplyCallbackAsync(PaymentCallbackResult result, CancellationToken ct = default)
    {
        var order = await _orders.GetByPaymentProviderOrderIdAsync(result.ProviderOrderId, ct);

        if (order is null && !string.IsNullOrWhiteSpace(result.MerchantReference))
            order = await _orders.GetByNumberAsync(result.MerchantReference.Trim().ToUpperInvariant(), ct);

        if (order is null || !order.IsOnlinePayment)
            return new ApplyPaymentResult(PaymentOutcome.NotFound);

        var number = order.OrderNumber;

        if (result.Pending)
            return new ApplyPaymentResult(PaymentOutcome.Pending, number);

        PaymentOutcome outcome;

        if (result.Voided || result.Refunded)
        {
            // The provider reversed a payment (done in their dashboard).
            if (order.PaymentStatus is PaymentStatus.Paid or PaymentStatus.RefundDue)
            {
                order.MarkRefunded();
                outcome = PaymentOutcome.Refunded;
            }
            else
            {
                return new ApplyPaymentResult(PaymentOutcome.AlreadyApplied, number);
            }
        }
        else if (result.Success)
        {
            // Never trust an amount we did not compute ourselves.
            if (result.AmountCents != ToCents(order.Total) ||
                !string.Equals(result.Currency, order.Currency, StringComparison.OrdinalIgnoreCase))
            {
                return new ApplyPaymentResult(PaymentOutcome.AmountMismatch, number);
            }

            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                return new ApplyPaymentResult(
                    order.PaymentTransactionId == result.TransactionId
                        ? PaymentOutcome.AlreadyApplied
                        : PaymentOutcome.DuplicatePayment,
                    number);
            }

            if (order.Status == OrderStatus.Cancelled)
            {
                order.MarkPaidAfterCancellation(result.TransactionId);
                outcome = PaymentOutcome.PaidAfterCancellation;
            }
            else
            {
                order.MarkPaid(result.TransactionId);
                outcome = PaymentOutcome.Applied;
            }
        }
        else
        {
            if (order.PaymentStatus != PaymentStatus.Pending)
                return new ApplyPaymentResult(PaymentOutcome.AlreadyApplied, number);

            order.MarkPaymentFailed();
            outcome = PaymentOutcome.Failed;
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            return new ApplyPaymentResult(PaymentOutcome.Conflict, number);
        }

        return new ApplyPaymentResult(outcome, number);
    }

    // ------------------------------------------------------------ helpers

    private static PaymentRequest BuildRequest(Order order, StartPaymentContext context)
    {
        var items = order.Items
            .Select(i => new PaymentRequestItem(
                Truncate($"{i.PerfumeNameEn} {i.SizeMl}ml", 50),
                ToCents(i.UnitPrice),
                i.Quantity))
            .ToList();

        if (order.ShippingFee > 0)
            items.Add(new PaymentRequestItem("Shipping", ToCents(order.ShippingFee), 1));

        var nameParts = order.ShippingAddress.FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var first = nameParts.Length > 0 ? nameParts[0] : "Customer";
        var last = nameParts.Length > 1 ? nameParts[1] : "NA";

        // 01012345678  ->  +201012345678
        var phone = order.ShippingAddress.Phone;
        if (phone.StartsWith('0'))
            phone = "+20" + phone[1..];

        return new PaymentRequest(
            order.OrderNumber,
            ToCents(order.Total),
            order.Currency,
            first, last,
            context.CustomerEmail,
            phone,
            items,
            context.ReturnUrl,
            context.WebhookUrl);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
