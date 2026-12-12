namespace KeyGate.Core.Audit;

/// <summary>The vocabulary of the audit log: "{target}.{what happened}".</summary>
public static class AuditActions
{
    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
}

public static class AuditTargets
{
    public const string User = "user";
}
