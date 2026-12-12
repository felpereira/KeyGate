using KeyGate.Core.Dtos;

namespace KeyGate.Core.Services;

/// <summary>Who can still sign in. Records are kept: nothing here deletes a user.</summary>
public interface IUserAccessService
{
    /// <summary>Refuses new sign-ins, ends the sessions and revokes what was granted.</summary>
    Task DeactivateUserAsync(Guid userId, CancellationToken cancellationToken);

    Task ActivateUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Sets a temporary password, lifts a lockout, ends the sessions and revokes what was granted.</summary>
    Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, CancellationToken cancellationToken);
}
