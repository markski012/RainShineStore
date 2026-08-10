using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Ordering.Infrastructure.Idempotency;

namespace RainShineStore.Ordering.Infrastructure.EntityConfigurations
{
    class ClientRequestEntityTypeConfiguration
     : IEntityTypeConfiguration<ClientRequest>
    {
        public void Configure(EntityTypeBuilder<ClientRequest> requestConfiguration)
        {
            requestConfiguration.ToTable("requests");
        }
    }
}
