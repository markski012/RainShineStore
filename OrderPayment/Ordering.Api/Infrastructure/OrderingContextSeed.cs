using RainShineStore.Ordering.Domain.AggregatesModel.BuyerAggregate;
using RainShineStore.Ordering.Domain.SeedWork;
using RainShineStore.Ordering.Infrastructure;

namespace RainShineStore.Ordering.Api.Infrastructure
{
    public class OrderingContextSeed : IDbSeeder<OrderingContext>
    {
        public async Task SeedAsync(OrderingContext context)
        {

            if (!context.CardTypes.Any())
            {
                context.CardTypes.AddRange(GetPredefinedCardTypes());

                await context.SaveChangesAsync();
            }

            await context.SaveChangesAsync();
        }

        private static IEnumerable<CardType> GetPredefinedCardTypes()
        {
            return Enumeration.GetAll<CardType>();
        }
    }
}
