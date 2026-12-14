namespace KeyGate.Core.Audit;

/// <summary>The vocabulary of the audit log: "{target}.{what happened}".</summary>
public static class AuditActions
{
    public const string SignInFailed = "sign_in.failed";
    public const string SignInLockedOut = "sign_in.locked_out";
    public const string PasswordChanged = "password.changed";
    public const string TokenReuseDetected = "token.reuse_detected";
    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string UserDeactivated = "user.deactivated";
    public const string UserActivated = "user.activated";
    public const string PasswordReset = "user.password_reset";
    public const string RoleAssigned = "user.role_assigned";
    public const string RoleRemoved = "user.role_removed";
    public const string ApplicationCreated = "application.created";
    public const string ApplicationUpdated = "application.updated";
    public const string RoleCreated = "role.created";
    public const string ClientCreated = "client.created";
    public const string ClientSecretRotated = "client.secret_rotated";
    public const string ClientUpdated = "client.updated";
    public const string ClientDeactivated = "client.deactivated";
    public const string ClientActivated = "client.activated";
    public const string ApplicationDeactivated = "application.deactivated";
    public const string ApplicationActivated = "application.activated";
    public const string RoleDeleted = "role.deleted";
}

public static class AuditTargets
{
    public const string User = "user";
    public const string Application = "application";
    public const string Role = "role";
    public const string Client = "client";
}
