using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Catalog.Api.Model;

namespace RainShineStore.Catalog.Api.Infrastructure.EntityConfigurations
{
    class ProductReviewEntityTypeConfiguration : IEntityTypeConfiguration<ProductReview>
    {
        public void Configure(EntityTypeBuilder<ProductReview> builder)
        {
            builder.ToTable("ProductReviews");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.ReviewerName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(r => r.ReviewerEmail)
                .HasMaxLength(200);

            builder.Property(r => r.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(r => r.Body)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(r => r.Rating)
                .IsRequired();

            builder.Property(r => r.CreatedAt)
                .IsRequired();

            builder.HasOne(r => r.CatalogItem)
                .WithMany()
                .HasForeignKey(r => r.CatalogItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(r => r.CatalogItemId);
            builder.HasIndex(r => r.CreatedAt);
        }
    }
}
