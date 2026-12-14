using KeyGate.Core.Entities;

namespace KeyGate.Core.Services;

public enum SignInStatus
{
    Failed,
    Succeeded,
    PasswordChangeRequired
}

public record SignInOutcome(SignInStatus Status, KeyGateUser? User = null);

public enum PasswordChangeStatus
{
    Changed,
    Rejected,

    /// <summary>The temporary sign-in is no longer valid: reset, deactivated or already changed.</summary>
    Expired
}

public record PasswordChangeOutcome(PasswordChangeStatus Status, string? Reason = null, KeyGateUser? User = null);

public record PasswordChangeRequest(Guid UserId, string SecurityStamp, string NewPassword, string Confirmation)
{
    // A record prints its values, and MVC logs action arguments.
    public override string ToString() => nameof(PasswordChangeRequest);
}

public interface ISignInService
{
    Task<SignInOutcome> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    Task<PasswordChangeOutcome> ChangeTemporaryPasswordAsync(
        PasswordChangeRequest request, CancellationToken cancellationToken);
}
