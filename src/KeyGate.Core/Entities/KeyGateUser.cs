using Microsoft.AspNetCore.Identity;

namespace KeyGate.Core.Entities;

public class KeyGateUser : IdentityUser<Guid>
{
    public KeyGateUser()
    {
        Id = Guid.CreateVersion7();
    }

    public required string DisplayName { get; set; }

    public bool IsDisabled { get; set; }

    public bool MustChangePassword { get; set; }
}
