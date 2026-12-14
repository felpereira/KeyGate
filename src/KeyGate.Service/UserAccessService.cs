using FluentValidation;
using KeyGate.Core.Audit;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class UserAccessService(
    UserManager<KeyGateUser> userManager,
    ISessionRevocationService revocation,
    IAuditService audit,
    IAdminGuard adminGuard,
    IValidator<ResetPasswordRequest> resetValidator,
    IUnitOfWork unitOfWork) : IUserAccessService
{
    public async Task DeactivateUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(userId);
        await adminGuard.ExecuteGuardedAsync(
            async token =>
            {
                user.IsDisabled = true;
                // The new stamp ends the SSO session and outdates the tokens issued under the old one.
                (await userManager.UpdateSecurityStampAsync(user)).ThrowIfFailed();
                await revocation.RevokeUserAsync(user.Id, token);
                await RecordAsync(AuditActions.UserDeactivated, user, token);
            },
            cancellationToken);
    }

    public async Task ActivateUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(userId);
        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                user.IsDisabled = false;
                (await userManager.UpdateAsync(user)).ThrowIfFailed();
                await RecordAsync(AuditActions.UserActivated, user, token);
            },
            cancellationToken);
    }

    public async Task ResetPasswordAsync(
        Guid userId, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await resetValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await FindUserAsync(userId);
        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                user.MustChangePassword = true;
                user.LockoutEnd = null;
                user.AccessFailedCount = 0;
                (await userManager.RemovePasswordAsync(user)).ThrowIfFailed();
                // Saves the user with a new security stamp.
                (await userManager.AddPasswordAsync(user, request.TemporaryPassword!)).ThrowIfFailed();
                await revocation.RevokeUserAsync(user.Id, token);
                await RecordAsync(AuditActions.PasswordReset, user, token);
            },
            cancellationToken);
    }

    private async Task<KeyGateUser> FindUserAsync(Guid userId) =>
        await userManager.FindByIdAsync(userId.ToString()) ?? throw new ResourceNotFoundException("user");

    private Task RecordAsync(string action, KeyGateUser user, CancellationToken cancellationToken) =>
        audit.RecordAsync(action, AuditTargets.User, user.Id.ToString(), cancellationToken);
}
