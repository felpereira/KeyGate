using System.Security.Claims;
using KeyGate.Core.Services;

namespace KeyGate.API.Security;

public class CurrentActor(IHttpContextAccessor accessor) : ICurrentActor
{
    public Guid? UserId =>
        accessor.HttpContext?.User is { } user
            ? user.FindUserId() ?? ParseId(user.FindFirstValue(ClaimTypes.NameIdentifier))
            : null;

    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    private static Guid? ParseId(string? value) => Guid.TryParse(value, out var id) ? id : null;
}
