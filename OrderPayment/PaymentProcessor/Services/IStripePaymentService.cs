namespace RainShineStore.PaymentProcessor.Services
{
    public interface IStripePaymentService
    {
        Task<string> CreatePaymentIntentAsync(int orderId, decimal amount, string currency = "php");
        Task<bool> HasSucceededPaymentForOrderAsync(int orderId);
        Task<bool> ConfirmPaymentAsync(string paymentIntentId);
        Task<string> CancelPaymentAsync(string paymentIntentId);
        Task<string> CreateRefundAsync(string paymentIntentId, decimal? amount = null);
    }
}
