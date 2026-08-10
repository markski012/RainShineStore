namespace RainShineStore.Ordering.Api.Application.Queries
{
    public interface IOrderQueries
    {
        Task<Order> GetOrderAsync(int id);

        Task<PaymentOrder?> GetOrderForPaymentAsync(int id);

        Task<IEnumerable<OrderSummary>> GetOrdersFromUserAsync(string userId);

        Task<IEnumerable<CardType>> GetCardTypesAsync();

        // Admin queries
        Task<IEnumerable<OrderSummary>> GetAllOrdersAsync(int pageIndex, int pageSize, string? status = null);

        Task<int> GetTotalOrdersCountAsync(string? status = null);

        Task<IEnumerable<OrderSummary>> GetRecentOrdersAsync(int count = 10);

        Task<OrderStats> GetOrderStatsAsync();
    }
}
