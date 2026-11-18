using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Perfume.Application.Payments;

namespace Perfume.Infrastructure.Payments;

internal sealed class PaymobGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly PaymobOptions _options;
    private readonly ILogger<PaymobGateway> _logger;

    public PaymobGateway(HttpClient http, IOptions<PaymobOptions> options, ILogger<PaymobGateway> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsEnabled => true;

    // ------------------------------------------------------------ create the payment

    public async Task<PaymentStartResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default)
    {
        var billing = new
        {
            first_name = request.CustomerFirstName,
            last_name = request.CustomerLastName,
            email = request.CustomerEmail,
            phone_number = request.CustomerPhone,
            apartment = "NA", floor = "NA", street = "NA", building = "NA",
            shipping_method = "NA", postal_code = "NA", city = "NA", country = "EG", state = "NA"
        };

        var payload = new Dictionary<string, object?>
        {
            ["amount"] = request.AmountCents,
            ["currency"] = request.Currency,
            ["payment_methods"] = _options.IntegrationIds,
            ["items"] = request.Items.Select(i => new
            {
                name = i.Name,
                amount = i.UnitAmountCents,
                description = i.Name,
                quantity = i.Quantity
            }).ToArray(),
            ["billing_data"] = billing,
            ["customer"] = new
            {
                first_name = request.CustomerFirstName,
                last_name = request.CustomerLastName,
                email = request.CustomerEmail
            },
            ["special_reference"] = request.OrderNumber,
            ["redirection_url"] = request.ReturnUrl
        };

        // A public address is required for server-to-server notifications (not available on localhost).
        if (!string.IsNullOrWhiteSpace(request.WebhookUrl))
            payload["notification_url"] = request.WebhookUrl;

        using var message = new HttpRequestMessage(HttpMethod.Post, "v1/intention/")
        {
            Content = JsonContent.Create(payload)
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Token", _options.SecretKey);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(message, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Could not reach Paymob.");
            throw new PaymentGatewayException("The payment service is unreachable.", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Paymob rejected the payment request with status {Status}: {Body}",
                    (int)response.StatusCode, body.Length > 600 ? body[..600] : body);
                throw new PaymentGatewayException("The payment service rejected the request.");
            }

            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;

                var clientSecret = root.GetProperty("client_secret").GetString();

                // The order id that comes back inside webhooks/redirects.
                var providerOrderId = ReadScalar(root, "intention_order_id");
                if (string.IsNullOrEmpty(providerOrderId))
                    providerOrderId = ReadScalar(root, "id");

                if (string.IsNullOrWhiteSpace(clientSecret) || string.IsNullOrWhiteSpace(providerOrderId))
                    throw new PaymentGatewayException("The payment service returned an unexpected response.");

                var redirectUrl =
                    $"{_options.BaseUrl.TrimEnd('/')}/unifiedcheckout/?publicKey={Uri.EscapeDataString(_options.PublicKey)}&clientSecret={Uri.EscapeDataString(clientSecret)}";

                return new PaymentStartResult(providerOrderId, redirectUrl);
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                _logger.LogError(ex, "Unexpected response from Paymob.");
                throw new PaymentGatewayException("The payment service returned an unexpected response.", ex);
            }
        }
    }

    // ------------------------------------------------------------ webhook (server to server)

    public CallbackParseResult ParseWebhook(string body, string? signature)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (!root.TryGetProperty("type", out var type) || type.GetString() != "TRANSACTION" ||
                !root.TryGetProperty("obj", out var obj) || obj.ValueKind != JsonValueKind.Object)
            {
                return new CallbackParseResult(CallbackParseStatus.Ignored);
            }

            string Value(string path) => ReadPath(obj, path);

            if (!Verify(Value, signature))
                return new CallbackParseResult(CallbackParseStatus.Invalid);

            return Build(Value, "order.id", "order.merchant_order_id");
        }
        catch (JsonException)
        {
            return new CallbackParseResult(CallbackParseStatus.Invalid);
        }
    }

    // ------------------------------------------------------------ redirect (customer's browser)

    public CallbackParseResult ParseRedirect(IReadOnlyDictionary<string, string> query)
    {
        string Value(string path)
        {
            // In the redirect the nested "order.id" arrives as plain "order".
            var key = path == "order.id" ? "order" : path;
            return query.TryGetValue(key, out var v) ? v : string.Empty;
        }

        query.TryGetValue("hmac", out var signature);

        if (!Verify(Value, signature))
            return new CallbackParseResult(CallbackParseStatus.Invalid);

        return Build(Value, "order.id", "merchant_order_id");
    }

    // ------------------------------------------------------------ shared parsing

    private bool Verify(Func<string, string> value, string? signature)
    {
        var data = new StringBuilder();
        foreach (var field in PaymobSignature.SignedFields)
            data.Append(value(field));

        return PaymobSignature.IsValid(data.ToString(), signature, _options.HmacSecret);
    }

    private static CallbackParseResult Build(Func<string, string> value, string orderIdPath, string merchantRefPath)
    {
        if (!long.TryParse(value("amount_cents"), out var amountCents))
            return new CallbackParseResult(CallbackParseStatus.Invalid);

        var callback = new PaymentCallbackResult(
            ProviderOrderId: value(orderIdPath),
            MerchantReference: value(merchantRefPath),
            TransactionId: value("id"),
            AmountCents: amountCents,
            Currency: value("currency"),
            Success: value("success") == "true",
            Pending: value("pending") == "true",
            Voided: value("is_voided") == "true",
            Refunded: value("is_refunded") == "true");

        if (string.IsNullOrEmpty(callback.ProviderOrderId) || string.IsNullOrEmpty(callback.TransactionId))
            return new CallbackParseResult(CallbackParseStatus.Invalid);

        return new CallbackParseResult(CallbackParseStatus.Valid, callback);
    }

    /// <summary>Reads "a.b.c" from JSON as the exact text Paymob signs (booleans in lower case).</summary>
    private static string ReadPath(JsonElement element, string path)
    {
        var current = element;

        foreach (var part in path.Split('.'))
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out current))
                return string.Empty;
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString() ?? string.Empty,
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => current.GetRawText(),
            _ => string.Empty
        };
    }

    private static string? ReadScalar(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }
}
