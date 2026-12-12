namespace KeyGate.Core.Entities;

public class UserRoleAssignment : BaseEntity
{
    public required Guid UserId { get; set; }

    public required Guid RoleId { get; set; }
}
