namespace KeyGate.Core.Audit;

/// <summary>The vocabulary of the audit log: "{target}.{what happened}".</summary>
public static class AuditActions
{
    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string RoleAssigned = "user.role_assigned";
    public const string RoleRemoved = "user.role_removed";
    public const string ApplicationCreated = "application.created";
    public const string ApplicationUpdated = "application.updated";
    public const string RoleCreated = "role.created";
    public const string ClientCreated = "client.created";
    public const string ClientSecretRotated = "client.secret_rotated";
}

public static class AuditTargets
{
    public const string User = "user";
    public const string Application = "application";
    public const string Role = "role";
    public const string Client = "client";
}
