using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KeyGate.Repository.Configurations;

internal sealed class KeyGateUserConfiguration : IEntityTypeConfiguration<KeyGateUser>
{
    public void Configure(EntityTypeBuilder<KeyGateUser> builder)
    {
        builder.Property(user => user.DisplayName).HasMaxLength(200);

        // Identity indexes the e-mail without uniqueness; KeyGate signs users in by e-mail.
        builder.HasIndex(user => user.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
    }
}
