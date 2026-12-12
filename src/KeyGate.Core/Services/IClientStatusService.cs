namespace KeyGate.Core.Services;

public interface IClientStatusService
{
    /// <summary>False when the client or its application is deactivated. An unknown client is not judged here.</summary>
    Task<bool> IsClientActiveAsync(string clientId, CancellationToken cancellationToken);
}
