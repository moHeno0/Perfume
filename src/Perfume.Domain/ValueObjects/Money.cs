using Perfume.Domain.Common;

namespace Perfume.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    private Money() { Currency = "EGP"; }

    public Money(decimal amount, string currency = "EGP")
    {
        Amount = Guard.Positive(amount, "Amount");
        Currency = Guard.NotEmpty(currency, "Currency", 3).ToUpperInvariant();
    }

    public static Money operator *(Money money, int quantity) =>
        new(money.Amount * quantity, money.Currency);
}
