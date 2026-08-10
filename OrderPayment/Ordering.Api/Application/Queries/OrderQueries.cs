using Microsoft.EntityFrameworkCore;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;
using RainShineStore.Ordering.Infrastructure;

namespace RainShineStore.Ordering.Api.Application.Queries
{
    public class OrderQueries(OrderingContext context)
    : IOrderQueries
    {
        public async Task<Order> GetOrderAsync(int id)
        {
            var order = await context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .Include(o => o.Buyer)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order is null)
                throw new KeyNotFoundException();

            return new Order
            {
                OrderNumber = order.Id,
                TrackingNumber = order.TrackingNumber,
                Date = order.OrderDate,
                Description = order.Description,
                City = order.Address.City,
                Country = order.Address.Country,
                State = order.Address.State,
                Street = order.Address.Street,
                Zipcode = order.Address.ZipCode,
                Status = order.OrderStatus.ToString(),
                BuyerName = order.Buyer?.Name,
                Total = order.GetTotal(),
                OrderItems = order.OrderItems.Select(oi => new Orderitem
                {
                    ProductName = oi.ProductName,
                    Units = oi.Units,
                    UnitPrice = (double)oi.UnitPrice,
                    PictureUrl = oi.PictureUrl
                }).ToList()
            };
        }

        public Task<PaymentOrder?> GetOrderForPaymentAsync(int id)
            => context.Orders
                .AsNoTracking()
                .Where(order => order.Id == id)
                .Select(order => new PaymentOrder(
                    order.Id,
                    order.Buyer.IdentityGuid,
                    order.OrderStatus.ToString(),
                    order.OrderItems.Sum(item => item.UnitPrice * item.Units)))
                .SingleOrDefaultAsync();

        public async Task<IEnumerable<OrderSummary>> GetOrdersFromUserAsync(string userId)
        {
            return await context.Orders
                .AsNoTracking()
                .Where(o => o.Buyer.IdentityGuid == userId)
                .Select(o => new OrderSummary
                {
                    OrderNumber = o.Id,
                    TrackingNumber = o.TrackingNumber,
                    Date = o.OrderDate,
                    Status = o.OrderStatus.ToString(),
                    Total = (double)o.OrderItems.Sum(oi => oi.UnitPrice * oi.Units),
                    BuyerName = o.Buyer != null ? o.Buyer.Name : string.Empty,
                    ItemCount = o.OrderItems.Count
                })
                .ToListAsync();
        }

        public async Task<IEnumerable<CardType>> GetCardTypesAsync() =>
            await context.CardTypes
                .AsNoTracking()
                .Select(c => new CardType { Id = c.Id, Name = c.Name })
                .ToListAsync();

        // Admin query implementations
        public async Task<IEnumerable<OrderSummary>> GetAllOrdersAsync(int pageIndex, int pageSize, string? status = null)
        {
            var query = context.Orders.AsNoTracking();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.OrderStatus.ToString() == status);
            }

            return await query
                .OrderByDescending(o => o.OrderDate)
                .Skip(pageIndex * pageSize)
                .Take(pageSize)
                .Select(o => new OrderSummary
                {
                    OrderNumber = o.Id,
                    TrackingNumber = o.TrackingNumber,
                    Date = o.OrderDate,
                    Status = o.OrderStatus.ToString(),
                    Total = (double)o.OrderItems.Sum(oi => oi.UnitPrice * oi.Units),
                    BuyerName = o.Buyer != null ? o.Buyer.Name : string.Empty,
                    ItemCount = o.OrderItems.Count
                })
                .ToListAsync();
        }

        public async Task<int> GetTotalOrdersCountAsync(string? status = null)
        {
            var query = context.Orders.AsNoTracking();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.OrderStatus.ToString() == status);
            }

            return await query.CountAsync();
        }

        public async Task<IEnumerable<OrderSummary>> GetRecentOrdersAsync(int count = 10)
        {
            return await context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .Take(count)
                .Select(o => new OrderSummary
                {
                    OrderNumber = o.Id,
                    TrackingNumber = o.TrackingNumber,
                    Date = o.OrderDate,
                    Status = o.OrderStatus.ToString(),
                    Total = (double)o.OrderItems.Sum(oi => oi.UnitPrice * oi.Units),
                    BuyerName = o.Buyer != null ? o.Buyer.Name : string.Empty,
                    ItemCount = o.OrderItems.Count
                })
                .ToListAsync();
        }

        public async Task<OrderStats> GetOrderStatsAsync()
        {
            var stats = await context.Orders
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    TotalOrders = g.Count(),
                    PendingOrders = g.Count(o => o.OrderStatus == OrderStatus.Submitted || o.OrderStatus == OrderStatus.AwaitingValidation),
                    ShippedOrders = g.Count(o => o.OrderStatus == OrderStatus.Shipped),
                    CancelledOrders = g.Count(o => o.OrderStatus == OrderStatus.Cancelled),
                    PaidOrders = g.Count(o => o.OrderStatus == OrderStatus.Paid || o.OrderStatus == OrderStatus.StockConfirmed),
                    TotalRevenue = g.SelectMany(o => o.OrderItems)
                        .Sum(oi => (decimal?)(oi.UnitPrice * oi.Units)) ?? 0
                })
                .SingleOrDefaultAsync();

            var totalOrders = stats?.TotalOrders ?? 0;
            var totalRevenue = stats?.TotalRevenue ?? 0;

            return new OrderStats
            {
                TotalOrders = totalOrders,
                PendingOrders = stats?.PendingOrders ?? 0,
                ShippedOrders = stats?.ShippedOrders ?? 0,
                CancelledOrders = stats?.CancelledOrders ?? 0,
                PaidOrders = stats?.PaidOrders ?? 0,
                TotalRevenue = totalRevenue,
                AverageOrderValue = totalOrders > 0 ? totalRevenue / totalOrders : 0
            };
        }
    }
}
