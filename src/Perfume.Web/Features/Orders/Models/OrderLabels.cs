using Perfume.Domain.Enums;

namespace Perfume.Web.Features.Orders.Models;

public static class OrderLabels
{
    public static string For(OrderStatus status, bool ar) => status switch
    {
        OrderStatus.Pending => ar ? "قيد المعالجة" : "Pending",
        OrderStatus.Confirmed => ar ? "تم التأكيد" : "Confirmed",
        OrderStatus.Shipped => ar ? "تم الشحن" : "Shipped",
        OrderStatus.Delivered => ar ? "تم التسليم" : "Delivered",
        _ => ar ? "ملغي" : "Cancelled"
    };

    public static string BadgeClass(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "bg-warning text-dark",
        OrderStatus.Confirmed => "bg-info text-dark",
        OrderStatus.Shipped => "bg-primary",
        OrderStatus.Delivered => "bg-success",
        _ => "bg-secondary"
    };

    public static string For(PaymentMethod method, bool ar) => method switch
    {
        PaymentMethod.CashOnDelivery => ar ? "الدفع عند الاستلام" : "Cash on delivery",
        _ => ar ? "دفع أونلاين" : "Online payment"
    };

    public static string PaymentLabel(PaymentMethod method, PaymentStatus status, bool ar) => status switch
    {
        PaymentStatus.Paid => ar ? "تم الدفع" : "Paid",
        PaymentStatus.Failed => ar ? "فشل الدفع" : "Payment failed",
        PaymentStatus.RefundDue => ar ? "مطلوب استرداد" : "Refund due",
        PaymentStatus.Refunded => ar ? "تم الاسترداد" : "Refunded",
        _ => method == PaymentMethod.Online
            ? (ar ? "بانتظار الدفع" : "Awaiting payment")
            : (ar ? "الدفع عند الاستلام" : "Pay on delivery")
    };

    public static string PaymentBadgeClass(PaymentMethod method, PaymentStatus status) => status switch
    {
        PaymentStatus.Paid => "bg-success",
        PaymentStatus.Failed => "bg-danger",
        PaymentStatus.RefundDue => "bg-warning text-dark",
        PaymentStatus.Refunded => "bg-info text-dark",
        _ => method == PaymentMethod.Online ? "bg-warning text-dark" : "bg-secondary"
    };
}
