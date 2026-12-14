namespace KeyGate.Core.Entities;

/// <summary>What happened and to whom. Deliberately has no free text field, so no secret can land in it.</summary>
public class AuditEntry : BaseEntity
{
    public required DateTime OccurredAtUtc { get; set; }

    public Guid? ActorUserId { get; set; }

    public required string Action { get; set; }

    public required string TargetType { get; set; }

    public string? TargetId { get; set; }

    public string? IpAddress { get; set; }
}
