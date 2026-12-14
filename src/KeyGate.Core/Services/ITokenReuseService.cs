namespace KeyGate.Core.Services;

public interface ITokenReuseService
{
    /// <summary>Records the event when a code or refresh token that was already used is presented again.</summary>
    Task RecordIfReusedAsync(string tokenId, CancellationToken cancellationToken);
}
