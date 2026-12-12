using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class SignInService(UserManager<KeyGateUser> userManager, IUnitOfWork unitOfWork) : ISignInService
{
    private const int MaximumCountingAttempts = 10;

    private static readonly SignInOutcome Failure = new(SignInStatus.Failed);

    public async Task<SignInOutcome> CheckCredentialsAsync(
        string email, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // Costs what a real check costs, so the response time does not reveal which e-mails exist.
            userManager.PasswordHasher.HashPassword(new KeyGateUser { DisplayName = "" }, password);
            return Failure;
        }

        var isLockedOut = await userManager.IsLockedOutAsync(user);
        var matches = await userManager.CheckPasswordAsync(user, password);
        if (isLockedOut || user.IsDisabled)
        {
            return Failure;
        }

        if (!matches)
        {
            await CountFailureAsync(user.Id);
            return Failure;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return new SignInOutcome(SignInStatus.Succeeded, user);
    }

    // Parallel guesses race for the counter. A lost update is retried, so every failure counts.
    private async Task CountFailureAsync(Guid userId)
    {
        for (var attempt = 0; attempt < MaximumCountingAttempts; attempt++)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null || (await userManager.AccessFailedAsync(user)).Succeeded)
            {
                return;
            }

            unitOfWork.ClearChanges();
        }

        throw new InvalidOperationException("The failed sign-in could not be counted.");
    }
}
