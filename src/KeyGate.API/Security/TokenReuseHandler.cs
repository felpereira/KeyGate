using KeyGate.Core.Services;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace KeyGate.API.Security;

/// <summary>Looks at a presented token before OpenIddict refuses it and revokes its chain.</summary>
public class TokenReuseHandler(ITokenReuseService reuse) : IOpenIddictServerHandler<ValidateTokenContext>
{
    public async ValueTask HandleAsync(ValidateTokenContext context)
    {
        if (context.Principal?.GetTokenId() is { } tokenId)
        {
            await reuse.RecordIfReusedAsync(tokenId, context.CancellationToken);
        }
    }
}
