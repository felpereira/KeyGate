namespace KeyGate.Core.Dtos;

public record CreateUserRequest(string? Email, string? DisplayName, string? TemporaryPassword);

/// <summary>A user as the administrative API shows it: never with a password or hash.</summary>
public record UserResponse(Guid Id, string Email, string DisplayName, bool IsDisabled, bool MustChangePassword);
