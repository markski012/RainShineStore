using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Catalog.Api.Model;

namespace RainShineStore.Catalog.Api.Infrastructure.EntityConfigurations
{
    class CatalogBrandEntityTypeConfiguration
    : IEntityTypeConfiguration<CatalogBrand>
    {
        public void Configure(EntityTypeBuilder<CatalogBrand> builder)
        {
            builder.ToTable("CatalogBrand");

            builder.Property(cb => cb.Brand)
                .HasMaxLength(100);
        }
    }
}
