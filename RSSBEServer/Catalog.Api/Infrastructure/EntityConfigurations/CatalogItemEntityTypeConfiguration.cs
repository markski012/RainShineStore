using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RainShineStore.Catalog.Api.Model;
using System.Text.Json;

namespace RainShineStore.Catalog.Api.Infrastructure.EntityConfigurations
{
    class CatalogItemEntityTypeConfiguration
    : IEntityTypeConfiguration<CatalogItem>
    {
        public void Configure(EntityTypeBuilder<CatalogItem> builder)
        {
            var embeddingConverter = new ValueConverter<float[], string>(
                embedding => embedding == null ? null : JsonSerializer.Serialize(embedding, (JsonSerializerOptions)null),
                storedValue => string.IsNullOrWhiteSpace(storedValue)
                    ? null
                    : JsonSerializer.Deserialize<float[]>(storedValue, (JsonSerializerOptions)null));

            var embeddingComparer = new ValueComparer<float[]>(
                (left, right) => EmbeddingsEqual(left, right),
                value => GetEmbeddingHashCode(value),
                value => value == null ? null : value.ToArray());

            builder.ToTable("Catalog");

            builder.Property(ci => ci.Name)
                .HasMaxLength(200);

            builder.Property(ci => ci.Embedding)
                .HasConversion(embeddingConverter)
                .Metadata.SetValueComparer(embeddingComparer);

            builder.HasOne(ci => ci.CatalogBrand)
                .WithMany();

            builder.HasOne(ci => ci.CatalogType)
                .WithMany();

            builder.HasIndex(ci => ci.Name);
        }

        private static bool EmbeddingsEqual(float[] left, float[] right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            return left.SequenceEqual(right);
        }

        private static int GetEmbeddingHashCode(float[] value)
        {
            if (value == null)
            {
                return 0;
            }

            var hash = new HashCode();
            foreach (var item in value)
            {
                hash.Add(item);
            }

            return hash.ToHashCode();
        }
    }
}
