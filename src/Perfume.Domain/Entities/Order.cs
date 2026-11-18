using System.Security.Cryptography;
using Perfume.Domain.Common;
using Perfume.Domain.Enums;
using Perfume.Domain.Exceptions;
using Perfume.Domain.ValueObjects;

namespace Perfume.Domain.Entities;

public sealed class Order : Entity
{
    private readonly List<OrderItem> _items = new();

    public string OrderNumber { get; private set; }
    public Guid UserId { get; private set; }
    public OrderStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public ShippingAddress ShippingAddress { get; private set; }
    public string Currency { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal ShippingFee { get; private set; }
    public decimal Total { get; private set; }

    public PaymentStatus PaymentStatus { get; private set; }
    public string? PaymentProviderOrderId { get; private set; }
    public string? PaymentTransactionId { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }

    public bool IsOnlinePayment => PaymentMethod == PaymentMethod.Online;

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // For EF Core
    private Order()
    {
        OrderNumber = null!;
        ShippingAddress = null!;
        Currency = "EGP";
    }

    private Order(Guid userId, ShippingAddress address, PaymentMethod paymentMethod, string currency)
    {
        OrderNumber = GenerateNumber();
        UserId = userId;
        ShippingAddress = address;
        PaymentMethod = paymentMethod;
        Currency = currency;
        Status = OrderStatus.Pending;
    }

    public static Order Place(
        Guid userId,
        ShippingAddress address,
        PaymentMethod paymentMethod,
        IReadOnlyCollection<OrderLine> lines,
        decimal shippingFee,
        string currency = "EGP")
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");

        ArgumentNullException.ThrowIfNull(address);

        if (lines is null || lines.Count == 0)
            throw new DomainException("An order must contain at least one item.");

        if (shippingFee < 0)
            throw new DomainException("Shipping fee cannot be negative.");

        var order = new Order(userId, address, paymentMethod,
            Guard.NotEmpty(currency, "Currency", 3).ToUpperInvariant());

        foreach (var line in lines)
            order._items.Add(new OrderItem(order.Id, line));

        order.Subtotal = order._items.Sum(i => i.LineTotal);
        order.ShippingFee = shippingFee;
        order.Total = order.Subtotal + shippingFee;

        return order;
    }

    public void Confirm()
    {
        if (IsOnlinePayment && PaymentStatus != PaymentStatus.Paid)
            throw new DomainException("An online order must be paid before it can be confirmed.");

        Transition(OrderStatus.Pending, OrderStatus.Confirmed);
    }

    public void Ship() => Transition(OrderStatus.Confirmed, OrderStatus.Shipped);

    public void Deliver()
    {
        Transition(OrderStatus.Shipped, OrderStatus.Delivered);

        // Cash on delivery: the money is collected at the door.
        if (PaymentMethod == PaymentMethod.CashOnDelivery && PaymentStatus == PaymentStatus.Pending)
        {
            PaymentStatus = PaymentStatus.Paid;
            PaidAtUtc = DateTime.UtcNow;
        }
    }

    /// <summary>Only allowed before the order ships. The caller is responsible for returning stock.</summary>
    public void Cancel()
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
            throw new DomainException("Only pending or confirmed orders can be cancelled.");

        Status = OrderStatus.Cancelled;

        // Money already taken must be refunded from the payment provider's dashboard.
        if (IsOnlinePayment && PaymentStatus == PaymentStatus.Paid)
            PaymentStatus = PaymentStatus.RefundDue;

        Touch();
    }

    private void Transition(OrderStatus from, OrderStatus to)
    {
        if (Status != from)
            throw new DomainException($"Cannot move an order from {Status} to {to}.");

        Status = to;
        Touch();
    }

    // ----------------------------------------------------------------- online payment

    public bool CanStartPayment(DateTime nowUtc, TimeSpan window) =>
        IsOnlinePayment &&
        Status == OrderStatus.Pending &&
        (PaymentStatus == PaymentStatus.Pending || PaymentStatus == PaymentStatus.Failed) &&
        CreatedAtUtc.Add(window) > nowUtc;

    public bool IsPaymentExpired(DateTime cutoffUtc) =>
        IsOnlinePayment &&
        Status == OrderStatus.Pending &&
        (PaymentStatus == PaymentStatus.Pending || PaymentStatus == PaymentStatus.Failed) &&
        CreatedAtUtc < cutoffUtc;

    public void AttachPaymentProviderOrder(string providerOrderId)
    {
        if (!IsOnlinePayment)
            throw new DomainException("Only online orders have a payment reference.");

        PaymentProviderOrderId = Guard.NotEmpty(providerOrderId, "Payment reference", 64);
        Touch();
    }

    public void MarkPaid(string transactionId)
    {
        if (!IsOnlinePayment)
            throw new DomainException("Only online orders are paid through the payment provider.");

        if (Status == OrderStatus.Cancelled)
            throw new DomainException("A cancelled order cannot be marked as paid.");

        PaymentStatus = PaymentStatus.Paid;
        PaymentTransactionId = Guard.NotEmpty(transactionId, "Transaction id", 64);
        PaidAtUtc = DateTime.UtcNow;
        Touch();
    }

    public void MarkPaymentFailed()
    {
        if (IsOnlinePayment && PaymentStatus == PaymentStatus.Pending)
        {
            PaymentStatus = PaymentStatus.Failed;
            Touch();
        }
    }

    /// <summary>The customer paid after the order had already been cancelled (e.g. the window expired).</summary>
    public void MarkPaidAfterCancellation(string transactionId)
    {
        if (!IsOnlinePayment || Status != OrderStatus.Cancelled)
            throw new DomainException("This order was not cancelled.");

        PaymentStatus = PaymentStatus.RefundDue;
        PaymentTransactionId = Guard.NotEmpty(transactionId, "Transaction id", 64);
        PaidAtUtc = DateTime.UtcNow;
        Touch();
    }

    public void MarkRefunded()
    {
        if (PaymentStatus is PaymentStatus.Paid or PaymentStatus.RefundDue)
        {
            PaymentStatus = PaymentStatus.Refunded;
            Touch();
        }
    }

    private static string GenerateNumber()
    {
        // No look-alike characters (0/O, 1/I) so customers can read it over the phone.
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        var suffix = new char[6];
        for (var i = 0; i < suffix.Length; i++)
            suffix[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];

        return $"PF-{DateTime.UtcNow:yyyyMMdd}-{new string(suffix)}";
    }
}
