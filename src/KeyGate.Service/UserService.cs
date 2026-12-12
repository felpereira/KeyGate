using FluentValidation;
using KeyGate.Core.Audit;
using KeyGate.Core.Dtos;
using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Service.Mapping;
using Microsoft.AspNetCore.Identity;

namespace KeyGate.Service;

public class UserService(
    UserManager<KeyGateUser> userManager,
    IGenericRepository<Application> applications,
    IGenericRepository<ApplicationRole> roles,
    IGenericRepository<UserRoleAssignment> assignments,
    IAuditService audit,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<PageRequest> pageValidator,
    IUnitOfWork unitOfWork) : IUserService
{
    private const string DuplicateEmailMessage = "A user with this e-mail already exists.";

    public async Task<UserResponse> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureEmailIsFreeAsync(request.Email!, null);

        var user = new KeyGateUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName!,
            MustChangePassword = true
        };
        await SaveUserAsync(
            user, () => userManager.CreateAsync(user, request.TemporaryPassword!), AuditActions.UserCreated,
            cancellationToken);

        return UserMapper.MapToResponse(user);
    }

    public async Task<PagedResult<UserResponse>> ListUsersAsync(
        PageRequest page, CancellationToken cancellationToken)
    {
        await pageValidator.ValidateAndThrowAsync(page, cancellationToken);
        var total = await userManager.Users.GroupBy(_ => 1).Select(group => group.Count())
            .MaterializeAsync(cancellationToken);
        var users = await userManager.Users
            .OrderBy(user => user.NormalizedEmail)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .MaterializeAsync(cancellationToken);

        return new PagedResult<UserResponse>(
            [.. users.Select(UserMapper.MapToResponse)], page.Page, page.PageSize, total.SingleOrDefault());
    }

    public async Task<UserDetailResponse> FetchUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(userId);
        return new UserDetailResponse(
            user.Id, user.Email!, user.DisplayName, user.IsDisabled, user.MustChangePassword,
            await ListRolesAsync(userId, cancellationToken));
    }

    public async Task<UserResponse> UpdateUserAsync(
        Guid userId, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await FindUserAsync(userId);
        await EnsureEmailIsFreeAsync(request.Email!, userId);

        user.Email = request.Email;
        user.UserName = request.Email;
        user.DisplayName = request.DisplayName!;
        await SaveUserAsync(user, () => userManager.UpdateAsync(user), AuditActions.UserUpdated, cancellationToken);

        return UserMapper.MapToResponse(user);
    }

    private async Task<KeyGateUser> FindUserAsync(Guid userId) =>
        await userManager.FindByIdAsync(userId.ToString()) ?? throw new ResourceNotFoundException("user");

    private async Task EnsureEmailIsFreeAsync(string email, Guid? ownerId)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null && existing.Id != ownerId)
        {
            throw new ConflictException(DuplicateEmailMessage);
        }
    }

    // Another request may take the e-mail after the check: Identity or the unique index then refuses.
    private async Task SaveUserAsync(
        KeyGateUser user, Func<Task<IdentityResult>> save, string action, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var result = await save();
                    if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
                    {
                        throw new ConflictException(DuplicateEmailMessage);
                    }

                    result.ThrowIfFailed();
                    await audit.RecordAsync(action, AuditTargets.User, user.Id.ToString(), token);
                },
                cancellationToken);
        }
        catch (PersistenceException)
        {
            await EnsureEmailIsFreeAsync(user.Email!, user.Id);
            throw;
        }
    }

    private async Task<IReadOnlyList<UserRoleResponse>> ListRolesAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var assigned = await assignments.ListAsync(assignment => assignment.UserId == userId, cancellationToken);
        var roleIds = assigned.Select(assignment => assignment.RoleId).ToList();
        var owned = await roles.ListAsync(role => roleIds.Contains(role.Id), cancellationToken);
        var applicationIds = owned.Select(role => role.ApplicationId).ToList();
        var keys = (await applications.ListAsync(
                application => applicationIds.Contains(application.Id), cancellationToken))
            .ToDictionary(application => application.Id, application => application.Key);

        return
        [
            .. owned.Select(role => new UserRoleResponse(keys[role.ApplicationId], role.Id, role.Name))
                .OrderBy(role => role.ApplicationKey, StringComparer.Ordinal)
                .ThenBy(role => role.Name, StringComparer.Ordinal)
        ];
    }
}
