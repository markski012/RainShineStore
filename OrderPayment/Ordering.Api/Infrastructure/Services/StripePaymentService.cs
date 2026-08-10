using Stripe;

namespace RainShineStore.Ordering.Api.Infrastructure.Services
{
    public class StripePaymentService(IConfiguration configuration) : IStripePaymentService
    {
        private const long WebhookToleranceSeconds = 300;
        private readonly string _publishableKey = GetRequiredSetting(configuration, "Stripe:PublishableKey");
        private readonly string _webhookSecret = GetRequiredSetting(configuration, "Stripe:WebhookSecret");
        private readonly StripeClient _client = new(GetRequiredSetting(configuration, "Stripe:SecretKey"));

        public string PublishableKey => _publishableKey;

        public async Task<StripePaymentIntentResult> CreatePaymentIntentAsync(
            int orderId,
            decimal amount,
            string currency,
            CancellationToken cancellationToken)
        {
            var amountInMinorUnits = ToMinorUnits(amount);
            var normalizedCurrency = NormalizeCurrency(currency);
            var options = new PaymentIntentCreateOptions
            {
                Amount = amountInMinorUnits,
                Currency = normalizedCurrency,
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true
                },
                Description = $"Payment for Order #{orderId}",
                Metadata = new Dictionary<string, string>
                {
                    ["order_id"] = orderId.ToString(),
                    ["order_total_minor"] = amountInMinorUnits.ToString()
                }
            };
            var requestOptions = new RequestOptions
            {
                IdempotencyKey = $"order-{orderId}-{normalizedCurrency}-{amountInMinorUnits}"
            };

            var intent = await new PaymentIntentService(_client)
                .CreateAsync(options, requestOptions, cancellationToken);
            if (string.IsNullOrWhiteSpace(intent.ClientSecret))
            {
                throw new StripeException("Stripe did not return a PaymentIntent client secret.");
            }

            return new StripePaymentIntentResult(intent.Id, intent.ClientSecret);
        }

        public Event ConstructWebhookEvent(string payload, string signatureHeader)
            => EventUtility.ConstructEvent(
                payload,
                signatureHeader,
                _webhookSecret,
                WebhookToleranceSeconds,
                throwOnApiVersionMismatch: false);

        public static long ToMinorUnits(decimal amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be greater than zero.");
            }

            return checked((long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero));
        }

        private static string NormalizeCurrency(string currency)
        {
            if (!string.Equals(currency, "php", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Only PHP payments are supported.", nameof(currency));
            }

            return "php";
        }

        private static string GetRequiredSetting(IConfiguration configuration, string key)
        {
            var value = configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Required Stripe setting is missing: {key}");
            }

            return value;
        }
    }
}
