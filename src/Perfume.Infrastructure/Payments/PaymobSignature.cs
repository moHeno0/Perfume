using System.Security.Cryptography;
using System.Text;

namespace Perfume.Infrastructure.Payments;

internal static class PaymobSignature
{
    /// <summary>
    /// The fields Paymob signs, in the order it concatenates them. "order.id" is "order" in the
    /// browser redirect; "source_data.*" are the card details nested in the webhook.
    /// </summary>
    public static readonly string[] SignedFields =
    {
        "amount_cents", "created_at", "currency", "error_occured", "has_parent_transaction", "id",
        "integration_id", "is_3d_secure", "is_auth", "is_capture", "is_refunded", "is_standalone_payment",
        "is_voided", "order.id", "owner", "pending", "source_data.pan", "source_data.sub_type",
        "source_data.type", "success"
    };

    public static bool IsValid(string signedData, string? signature, string secret)
    {
        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrEmpty(secret))
            return false;

        var computed = Convert.ToHexString(
            HMACSHA512.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signedData)))
            .ToLowerInvariant();

        // Constant-time comparison: the check can't be probed one character at a time.
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(computed),
            Encoding.ASCII.GetBytes(signature.Trim().ToLowerInvariant()));
    }
}
