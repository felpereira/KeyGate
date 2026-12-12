using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KeyGate.Repository.Configurations;

internal sealed class UserRoleAssignmentConfiguration : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> builder)
    {
        builder.HasIndex(assignment => new { assignment.UserId, assignment.RoleId }).IsUnique();
        builder.HasOne<KeyGateUser>().WithMany().HasForeignKey(assignment => assignment.UserId);
        builder.HasOne<ApplicationRole>().WithMany().HasForeignKey(assignment => assignment.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
