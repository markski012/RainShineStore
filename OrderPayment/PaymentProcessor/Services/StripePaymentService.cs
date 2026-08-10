using Stripe;

namespace RainShineStore.PaymentProcessor.Services
{
    public class StripePaymentService : IStripePaymentService
    {
        private readonly ILogger<StripePaymentService> _logger;
        private readonly string _secretKey;

        public StripePaymentService(IConfiguration configuration, ILogger<StripePaymentService> logger)
        {
            _logger = logger;
            _secretKey = configuration["Stripe:SecretKey"] ?? string.Empty;

            if (string.IsNullOrEmpty(_secretKey))
            {
                _logger.LogWarning("Stripe:SecretKey is not configured. Stripe payment operations will fail if invoked.");
            }
            else
            {
                StripeConfiguration.ApiKey = _secretKey;
            }
        }

        public async Task<string> CreatePaymentIntentAsync(int orderId, decimal amount, string currency = "php")
        {
            try
            {
                var options = new PaymentIntentCreateOptions
                {
                    Amount = (long)(amount * 100), // Stripe expects amount in cents
                    Currency = currency.ToLower(),
                    AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                    {
                        Enabled = true,
                    },
                    Metadata = new Dictionary<string, string>
                {
                    { "order_id", orderId.ToString() }
                },
                    Description = $"Payment for Order #{orderId}"
                };

                var service = new PaymentIntentService();
                var paymentIntent = await service.CreateAsync(options);

                _logger.LogInformation("Created PaymentIntent {PaymentIntentId} for Order {OrderId} with amount {Amount} {Currency}",
                    paymentIntent.Id, orderId, amount, currency.ToUpper());

                return paymentIntent.ClientSecret;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Failed to create PaymentIntent for Order {OrderId}", orderId);
                throw;
            }
        }

        public async Task<bool> ConfirmPaymentAsync(string paymentIntentId)
        {
            try
            {
                var service = new PaymentIntentService();
                var paymentIntent = await service.GetAsync(paymentIntentId);

                if (paymentIntent.Status == "succeeded")
                {
                    _logger.LogInformation("Payment {PaymentIntentId} succeeded", paymentIntentId);
                    return true;
                }

                _logger.LogWarning("Payment {PaymentIntentId} status is {Status}", paymentIntentId, paymentIntent.Status);
                return false;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Failed to confirm payment {PaymentIntentId}", paymentIntentId);
                return false;
            }
        }

        public async Task<bool> HasSucceededPaymentForOrderAsync(int orderId)
        {
            try
            {
                var options = new PaymentIntentSearchOptions
                {
                    Query = $"metadata['order_id']:'{orderId}' AND status:'succeeded'",
                    Limit = 10
                };
                var results = await new PaymentIntentService().SearchAsync(options);
                var succeeded = results.Data.Any(intent =>
                    intent.Status == "succeeded" &&
                    intent.Amount > 0 &&
                    intent.AmountReceived == intent.Amount &&
                    intent.Metadata.TryGetValue("order_total_minor", out var expectedAmount) &&
                    long.TryParse(expectedAmount, out var expected) &&
                    expected == intent.Amount);

                if (!succeeded)
                {
                    _logger.LogWarning("No fully paid Stripe PaymentIntent was found for order {OrderId}", orderId);
                }

                return succeeded;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Failed to find a succeeded PaymentIntent for order {OrderId}", orderId);
                throw;
            }
        }

        public async Task<string> CancelPaymentAsync(string paymentIntentId)
        {
            try
            {
                var service = new PaymentIntentService();
                var paymentIntent = await service.CancelAsync(paymentIntentId);

                _logger.LogInformation("Cancelled PaymentIntent {PaymentIntentId}", paymentIntentId);
                return paymentIntent.Id;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Failed to cancel payment {PaymentIntentId}", paymentIntentId);
                throw;
            }
        }

        public async Task<string> CreateRefundAsync(string paymentIntentId, decimal? amount = null)
        {
            try
            {
                var options = new RefundCreateOptions
                {
                    PaymentIntent = paymentIntentId
                };

                if (amount.HasValue)
                {
                    options.Amount = (long)(amount.Value * 100);
                }

                var service = new RefundService();
                var refund = await service.CreateAsync(options);

                _logger.LogInformation("Created refund {RefundId} for PaymentIntent {PaymentIntentId}",
                    refund.Id, paymentIntentId);

                return refund.Id;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Failed to create refund for PaymentIntent {PaymentIntentId}", paymentIntentId);
                throw;
            }
        }
    }
}
