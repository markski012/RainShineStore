using RainShineStore.Basket.Api.Model;
using RainShineStore.Basket.Api.Services;
using StackExchange.Redis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RainShineStore.Basket.Api.Repositories
{
    public class RedisBasketRepository : IBasketRepository
    {
        private readonly ILogger<RedisBasketRepository> _logger;
        private readonly RedisConnectionService _redisConnection;

        public RedisBasketRepository(ILogger<RedisBasketRepository> logger, RedisConnectionService redisConnection)
        {
            _logger = logger;
            _redisConnection = redisConnection;
        }

        // implementation:

        // - /basket/{id} "string" per unique basket
        private static RedisKey BasketKeyPrefix = "/basket/"u8.ToArray();
        // note on UTF8 here: library limitation (to be fixed) - prefixes are more efficient as blobs

        private static RedisKey GetBasketKey(string userId) => BasketKeyPrefix.Append(userId);

        public async Task<bool> DeleteBasketAsync(string id)
        {
            var database = await _redisConnection.GetDatabaseAsync();
            return await database.KeyDeleteAsync(GetBasketKey(id));
        }

        public async Task<CustomerBasket> GetBasketAsync(string customerId)
        {
            var database = await _redisConnection.GetDatabaseAsync();
            using var data = await database.StringGetLeaseAsync(GetBasketKey(customerId));

            if (data is null || data.Length == 0)
            {
                return null;
            }
            return JsonSerializer.Deserialize(data.Span, BasketSerializationContext.Default.CustomerBasket);
        }

        public async Task<CustomerBasket> UpdateBasketAsync(CustomerBasket basket)
        {
            var database = await _redisConnection.GetDatabaseAsync();
            var json = JsonSerializer.SerializeToUtf8Bytes(basket, BasketSerializationContext.Default.CustomerBasket);
            var created = await database.StringSetAsync(GetBasketKey(basket.BuyerId), json);

            if (!created)
            {
                _logger.LogInformation("Problem occurred persisting the item.");
                return null;
            }


            _logger.LogInformation("Basket item persisted successfully.");
            return basket;
        }
    }

    [JsonSerializable(typeof(CustomerBasket))]
    [JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
    public partial class BasketSerializationContext : JsonSerializerContext
    {

    }
}
