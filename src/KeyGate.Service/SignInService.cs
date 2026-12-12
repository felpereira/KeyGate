using KeyGate.Core.Entities;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class SignInService(UserManager<KeyGateUser> userManager) : ISignInService
{
    public async Task<SignInOutcome> CheckCredentialsAsync(
        string email, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !await userManager.CheckPasswordAsync(user, password))
        {
            return new SignInOutcome(SignInStatus.Failed);
        }

        return new SignInOutcome(SignInStatus.Succeeded, user);
    }
}
