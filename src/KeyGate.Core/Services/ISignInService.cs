using KeyGate.Core.Entities;

namespace KeyGate.Core.Services;

public enum SignInStatus
{
    Failed,
    Succeeded,
    PasswordChangeRequired
}

public record SignInOutcome(SignInStatus Status, KeyGateUser? User = null);

public interface ISignInService
{
    Task<SignInOutcome> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken);
}
