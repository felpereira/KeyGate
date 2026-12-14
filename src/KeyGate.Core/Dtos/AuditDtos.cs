namespace KeyGate.Core.Dtos;

public record AuditEntryResponse(
    Guid Id,
    DateTime OccurredAtUtc,
    Guid? ActorUserId,
    string Action,
    string TargetType,
    string? TargetId,
    string? IpAddress);

public record PageRequest(int Page = 1, int PageSize = 20);
