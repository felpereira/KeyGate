using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KeyGate.Repository.Configurations;

internal sealed class ApplicationRoleConfiguration : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> builder)
    {
        builder.Property(role => role.Name).HasMaxLength(100);
        builder.Property(role => role.NormalizedName).HasMaxLength(100);
        builder.HasIndex(role => new { role.ApplicationId, role.NormalizedName }).IsUnique();
        builder.HasOne<Application>().WithMany().HasForeignKey(role => role.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
