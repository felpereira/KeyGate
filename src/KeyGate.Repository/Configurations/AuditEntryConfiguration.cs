using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KeyGate.Repository.Configurations;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        // SQL Server stores no offset, so a value read back would not say it is UTC.
        builder.Property(entry => entry.OccurredAtUtc)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        builder.Property(entry => entry.Action).HasMaxLength(100);
        builder.Property(entry => entry.TargetType).HasMaxLength(50);
        builder.Property(entry => entry.TargetId).HasMaxLength(100);
        builder.Property(entry => entry.IpAddress).HasMaxLength(45);
        builder.HasIndex(entry => entry.OccurredAtUtc);
    }
}
