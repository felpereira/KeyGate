using KeyGate.Core.Audit;
using KeyGate.Core.Repositories;
using KeyGate.Core.Services;
using KeyGate.Core.Settings;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace KeyGate.Service;

public class TokenReuseService(
    IOpenIddictTokenManager tokenManager,
    IAuditService audit,
    IOptions<KeyGateOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ITokenReuseService
{
    public async Task RecordIfReusedAsync(string tokenId, CancellationToken cancellationToken)
    {
        var token = await tokenManager.FindByIdAsync(tokenId, cancellationToken);
        if (token is null || !await tokenManager.HasStatusAsync(token, Statuses.Redeemed, cancellationToken))
        {
            return;
        }

        // A refresh token presented again right after its use is a retried request, not a theft.
        if (await tokenManager.HasTypeAsync(token, TokenTypeIdentifiers.RefreshToken, cancellationToken)
            && await tokenManager.GetRedemptionDateAsync(token, cancellationToken) is { } redeemedAt
            && time.GetUtcNow() <= redeemedAt + options.Value.RefreshTokenReuseLeeway)
        {
            return;
        }

        var subject = await tokenManager.GetSubjectAsync(token, cancellationToken);
        await audit.RecordAsync(AuditActions.TokenReuseDetected, AuditTargets.User, subject, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
