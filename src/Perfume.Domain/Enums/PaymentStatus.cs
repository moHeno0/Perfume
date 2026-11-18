namespace Perfume.Domain.Enums;

public enum PaymentStatus
{
    /// <summary>Online: waiting for the customer to pay. Cash on delivery: to be collected at the door.</summary>
    Pending = 0,
    Paid = 1,
    Failed = 2,

    /// <summary>Money was taken but the order was cancelled: refund it from the payment provider's dashboard.</summary>
    RefundDue = 3,
    Refunded = 4
}
