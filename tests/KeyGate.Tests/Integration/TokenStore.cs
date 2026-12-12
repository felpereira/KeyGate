using KeyGate.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;

namespace KeyGate.Tests.Integration;

/// <summary>Reads the token entries OpenIddict keeps, to assert on what was persisted.</summary>
internal static class TokenStore
{
    public static Task<DateTime> ReadNewestRefreshExpirationAsync(this KeyGateFactory factory) =>
        factory.ExecuteScopeAsync(async provider =>
        {
            var tokens = await provider.GetRequiredService<KeyGateDbContext>()
                .Set<Core.Entities.KeyGateToken>()
                .Where(token => token.Type == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken)
                .ToListAsync();
            return tokens.Max(token => token.ExpirationDate!.Value);
        });
}
