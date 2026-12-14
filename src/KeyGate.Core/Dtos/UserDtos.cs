namespace KeyGate.Core.Dtos;

public record CreateUserRequest(string? Email, string? DisplayName, string? TemporaryPassword)
{
    // A record prints its values, and MVC logs action arguments.
    public override string ToString() => nameof(CreateUserRequest);
}

public record ResetPasswordRequest(string? TemporaryPassword)
{
    // A record prints its values, and MVC logs action arguments.
    public override string ToString() => nameof(ResetPasswordRequest);
}

public record UpdateUserRequest(string? Email, string? DisplayName);

public record UserRoleResponse(string ApplicationKey, Guid RoleId, string Name);

public record UserDetailResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsDisabled,
    bool MustChangePassword,
    IReadOnlyList<UserRoleResponse> Roles);

/// <summary>A user as the administrative API shows it: never with a password or hash.</summary>
public record UserResponse(Guid Id, string Email, string DisplayName, bool IsDisabled, bool MustChangePassword);
