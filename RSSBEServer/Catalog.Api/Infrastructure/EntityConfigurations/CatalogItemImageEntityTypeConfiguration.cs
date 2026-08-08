using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Catalog.Api.Model;

namespace RainShineStore.Catalog.Api.Infrastructure.EntityConfigurations
{
    class CatalogItemImageEntityTypeConfiguration : IEntityTypeConfiguration<CatalogItemImage>
    {
        public void Configure(EntityTypeBuilder<CatalogItemImage> builder)
        {
            builder.ToTable("CatalogItemImages");

            builder.HasKey(i => i.Id);

            builder.Property(i => i.FileName)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(i => i.Url)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(i => i.IsMain)
                .IsRequired();

            builder.Property(i => i.DisplayOrder)
                .IsRequired();

            builder.Property(i => i.CreatedAt)
                .IsRequired();

            builder.HasOne(i => i.CatalogItem)
                .WithMany(c => c.Images)
                .HasForeignKey(i => i.CatalogItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(i => i.CatalogItemId);
            builder.HasIndex(i => new { i.CatalogItemId, i.DisplayOrder });
        }
    }
}
