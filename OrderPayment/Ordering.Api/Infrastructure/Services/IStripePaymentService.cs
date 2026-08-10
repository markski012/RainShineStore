using Stripe;

namespace RainShineStore.Ordering.Api.Infrastructure.Services
{
    public interface IStripePaymentService
    {
        Task<StripePaymentIntentResult> CreatePaymentIntentAsync(
            int orderId,
            decimal amount,
            string currency,
            CancellationToken cancellationToken);

        Event ConstructWebhookEvent(string payload, string signatureHeader);
    }

    public record StripePaymentIntentResult(string Id, string ClientSecret);
}
