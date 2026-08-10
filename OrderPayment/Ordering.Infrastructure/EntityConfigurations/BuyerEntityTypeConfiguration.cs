using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Ordering.Domain.AggregatesModel.BuyerAggregate;

namespace RainShineStore.Ordering.Infrastructure.EntityConfigurations
{
    class BuyerEntityTypeConfiguration
    : IEntityTypeConfiguration<Buyer>
    {
        public void Configure(EntityTypeBuilder<Buyer> buyerConfiguration)
        {
            buyerConfiguration.ToTable("buyers");

            buyerConfiguration.Ignore(b => b.DomainEvents);

            SqlServerPropertyBuilderExtensions.UseHiLo(
                buyerConfiguration.Property(b => b.Id),
                "buyerseq");

            buyerConfiguration.Property(b => b.IdentityGuid)
                .HasMaxLength(200);

            buyerConfiguration.HasIndex("IdentityGuid")
                .IsUnique(true);

            buyerConfiguration.HasMany(b => b.PaymentMethods)
                .WithOne();
        }
    }
}
