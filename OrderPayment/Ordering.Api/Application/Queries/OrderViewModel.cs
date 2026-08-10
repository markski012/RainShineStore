namespace RainShineStore.Ordering.Api.Application.Queries
{
    public record Orderitem
    {
        public string ProductName { get; init; }
        public int Units { get; init; }
        public double UnitPrice { get; init; }
        public string PictureUrl { get; init; }
    }

    public record Order
    {
        public int OrderNumber { get; init; }
        public string TrackingNumber { get; init; }
        public DateTime Date { get; init; }
        public string Status { get; init; }
        public string Description { get; init; }
        public string Street { get; init; }
        public string City { get; init; }
        public string State { get; init; }
        public string Zipcode { get; init; }
        public string Country { get; init; }
        public string BuyerName { get; init; }
        public List<Orderitem> OrderItems { get; set; }
        public decimal Total { get; set; }
    }

    public record PaymentOrder(int OrderNumber, string BuyerId, string Status, decimal Total);

    public record OrderSummary
    {
        public int OrderNumber { get; init; }
        public string TrackingNumber { get; init; }
        public DateTime Date { get; init; }
        public string Status { get; init; }
        public double Total { get; init; }
        public string BuyerName { get; init; }
        public int ItemCount { get; init; }
    }

    public record CardType
    {
        public int Id { get; init; }
        public string Name { get; init; }
    }

    public record OrderStats
    {
        public int TotalOrders { get; init; }
        public int PendingOrders { get; init; }
        public int ShippedOrders { get; init; }
        public int CancelledOrders { get; init; }
        public int PaidOrders { get; init; }
        public decimal TotalRevenue { get; init; }
        public decimal AverageOrderValue { get; init; }
    }
}
