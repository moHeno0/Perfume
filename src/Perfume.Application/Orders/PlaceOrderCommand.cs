using Perfume.Domain.Enums;

namespace Perfume.Application.Orders;

public sealed record PlaceOrderCommand(
    Guid UserId,
    string FullName,
    string Phone,
    string Governorate,
    string City,
    string AddressLine,
    string? Notes,
    PaymentMethod PaymentMethod = PaymentMethod.CashOnDelivery);
