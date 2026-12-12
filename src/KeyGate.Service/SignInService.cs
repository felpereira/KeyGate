using KeyGate.Core.Audit;
using KeyGate.Core.Entities;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class SignInService(
    UserManager<KeyGateUser> userManager, IAuditService audit, IUnitOfWork unitOfWork) : ISignInService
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
            // No account to point at, and what was typed is never recorded: it may be a password.
            return await RecordFailureAsync(null, cancellationToken);
        }

        var isLockedOut = await userManager.IsLockedOutAsync(user);
        var matches = await userManager.CheckPasswordAsync(user, password);
        if (isLockedOut || user.IsDisabled)
        {
            return await RecordFailureAsync(user.Id, cancellationToken);
        }

        if (!matches)
        {
            var userId = user.Id;
            if (await CountFailureAsync(userId))
            {
                await RecordAsync(AuditActions.SignInLockedOut, userId, cancellationToken);
            }

            return await RecordFailureAsync(userId, cancellationToken);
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
        if (!result.Succeeded)
        {
            return new PasswordChangeOutcome(PasswordChangeStatus.Expired);
        }

        await RecordAsync(AuditActions.PasswordChanged, user.Id, cancellationToken);
        return new PasswordChangeOutcome(PasswordChangeStatus.Changed, User: user);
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

    private async Task<SignInOutcome> RecordFailureAsync(Guid? userId, CancellationToken cancellationToken)
    {
        await RecordAsync(AuditActions.SignInFailed, userId, cancellationToken);
        return Failure;
    }

    private async Task RecordAsync(string action, Guid? userId, CancellationToken cancellationToken)
    {
        await audit.RecordAsync(action, AuditTargets.User, userId?.ToString(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // Parallel guesses race for the counter. A lost update is retried, so every failure counts.
    // Returns whether this failure locked the account.
    private async Task<bool> CountFailureAsync(Guid userId)
    {
        for (var attempt = 0; attempt < MaximumCountingAttempts; attempt++)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                return false;
            }

            if ((await userManager.AccessFailedAsync(user)).Succeeded)
            {
                return await userManager.IsLockedOutAsync(user);
            }

            unitOfWork.ClearChanges();
        }

        throw new InvalidOperationException("The failed sign-in could not be counted.");
    }
}
