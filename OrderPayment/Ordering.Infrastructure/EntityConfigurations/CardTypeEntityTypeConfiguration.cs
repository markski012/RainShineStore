using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Ordering.Domain.AggregatesModel.BuyerAggregate;

namespace RainShineStore.Ordering.Infrastructure.EntityConfigurations
{
    class CardTypeEntityTypeConfiguration
    : IEntityTypeConfiguration<CardType>
    {
        public void Configure(EntityTypeBuilder<CardType> cardTypesConfiguration)
        {
            cardTypesConfiguration.ToTable("cardtypes");

            cardTypesConfiguration.Property(ct => ct.Id)
                .ValueGeneratedNever();

            cardTypesConfiguration.Property(ct => ct.Name)
                .HasMaxLength(200);
        }
    }
}
