using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KeyGate.Repository.Configurations;

internal sealed class KeyGateClientConfiguration : IEntityTypeConfiguration<KeyGateClient>
{
    public void Configure(EntityTypeBuilder<KeyGateClient> builder) =>
        builder.HasOne<Application>().WithMany().HasForeignKey(client => client.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
}
