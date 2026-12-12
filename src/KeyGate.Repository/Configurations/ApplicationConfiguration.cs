using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KeyGate.Repository.Configurations;

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> builder)
    {
        builder.Property(application => application.Key).HasMaxLength(50);
        builder.Property(application => application.Name).HasMaxLength(200);
        builder.Property(application => application.Version).IsConcurrencyToken();
        builder.HasIndex(application => application.Key).IsUnique();
    }
}
