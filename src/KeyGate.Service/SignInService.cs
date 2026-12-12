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
        var status = user.MustChangePassword ? SignInStatus.PasswordChangeRequired : SignInStatus.Succeeded;
        return new SignInOutcome(status, user);
    }

    public async Task<PasswordChangeOutcome> ChangeTemporaryPasswordAsync(
        PasswordChangeRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.IsDisabled || !user.MustChangePassword
            || await userManager.GetSecurityStampAsync(user) != request.SecurityStamp)
        {
            return new PasswordChangeOutcome(PasswordChangeStatus.Expired);
        }

        var reason = await FindRejectionAsync(user, request);
        if (reason is not null)
        {
            return new PasswordChangeOutcome(PasswordChangeStatus.Rejected, reason);
        }

        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        // Saves the user. The concurrency stamp makes a parallel reset win over this change.
        var result = await userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded
            ? new PasswordChangeOutcome(PasswordChangeStatus.Changed, User: user)
            : new PasswordChangeOutcome(PasswordChangeStatus.Expired);
    }

    private async Task<string?> FindRejectionAsync(KeyGateUser user, PasswordChangeRequest request)
    {
        var minimum = userManager.Options.Password.RequiredLength;
        if (request.NewPassword.Length < minimum)
        {
            return $"A nova senha precisa ter pelo menos {minimum} caracteres.";
        }

        if (request.NewPassword != request.Confirmation)
        {
            return "A confirmação não confere com a nova senha.";
        }

        return await userManager.CheckPasswordAsync(user, request.NewPassword)
            ? "A nova senha precisa ser diferente da provisória."
            : null;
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
