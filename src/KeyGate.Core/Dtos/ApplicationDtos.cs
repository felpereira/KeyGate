namespace KeyGate.Core.Dtos;

public record CreateApplicationRequest(string? Key, string? Name);

public record UpdateApplicationRequest(string? Name);

public record ApplicationResponse(Guid Id, string Key, string Name, bool IsDisabled);

public record CreateRoleRequest(string? Name);

public record RoleResponse(Guid Id, Guid ApplicationId, string Name);
