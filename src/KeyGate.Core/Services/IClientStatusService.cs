namespace KeyGate.Core.Services;

public interface IClientStatusService
{
    /// <summary>False when the client or its application is deactivated. An unknown client is not judged here.</summary>
    Task<bool> IsClientActiveAsync(string clientId, CancellationToken cancellationToken);

    /// <summary>Whether an active client has a redirect URI at this web origin.</summary>
    Task<bool> IsOriginAllowedAsync(string origin, CancellationToken cancellationToken);
}
