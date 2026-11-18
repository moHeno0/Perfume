using Perfume.Application.Cart;
using Perfume.Application.Orders;

namespace Perfume.Web.Features.Checkout.Models;

public sealed class CheckoutViewModel
{
    public CheckoutViewModel(CheckoutForm form, CartDto cart)
    {
        Form = form;
        Cart = cart;
        ShippingFee = ShippingPolicy.Calculate(cart.Subtotal);
        Total = cart.Subtotal + ShippingFee;
    }

    public CheckoutForm Form { get; }
    public CartDto Cart { get; }
    public decimal ShippingFee { get; }
    public decimal Total { get; }
}
