using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KeyGate.SampleClient;

public sealed record SampleTokens(string AccessToken, string? RefreshToken);

/// <summary>Shows the user the address to sign in at and returns the one KeyGate redirected to.</summary>
public delegate Task<Uri> BrowserSignIn(Uri authorizeUrl, CancellationToken cancellationToken);

/// <summary>
/// The three flows, with nothing but HttpClient. A production application should use a certified OpenID Connect
/// library, which also validates the ID token.
/// </summary>
public sealed class SampleFlow(HttpClient http, SampleSettings settings, TextWriter output)
{
    private const string Scopes = "openid profile email offline_access";

    public async Task<SampleTokens> SignInAsync(BrowserSignIn signIn, CancellationToken cancellationToken)
    {
        var verifier = CreateRandom();
        var state = CreateRandom();
        var challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var authorizeUrl = new Uri(await FindEndpointAsync("authorization_endpoint", cancellationToken)
            + "?response_type=code"
            + $"&client_id={Uri.EscapeDataString(settings.ClientId)}"
            + $"&redirect_uri={Uri.EscapeDataString(settings.RedirectUri.OriginalString)}"
            + $"&scope={Uri.EscapeDataString(Scopes)}&state={state}"
            + $"&code_challenge={challenge}&code_challenge_method=S256");

        var callback = await signIn(authorizeUrl, cancellationToken);
        // The state ties the answer to this request: an answer to another one is refused.
        if (ReadQuery(callback, "state") != state)
        {
            throw new InvalidOperationException("The answer does not belong to this sign-in.");
        }

        var code = ReadQuery(callback, "code")
            ?? throw new InvalidOperationException($"Sign-in failed: {ReadQuery(callback, "error")}");
        var tokens = await RequestTokensAsync(
            new()
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = settings.ClientId,
                ["code"] = code,
                ["redirect_uri"] = settings.RedirectUri.OriginalString,
                ["code_verifier"] = verifier
            },
            cancellationToken);
        await output.WriteLineAsync($"Authorization Code with PKCE: signed in. {Describe(tokens.AccessToken)}");
        return tokens;
    }

    /// <summary>The refresh token is single use: keep the one returned here and discard the old one.</summary>
    public async Task<SampleTokens> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var tokens = await RequestTokensAsync(
            new()
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = settings.ClientId,
                ["refresh_token"] = refreshToken
            },
            cancellationToken);
        await output.WriteLineAsync($"Refresh Token: renewed. {Describe(tokens.AccessToken)}");
        return tokens;
    }

    public async Task<SampleTokens> RequestServiceTokenAsync(CancellationToken cancellationToken)
    {
        var tokens = await RequestTokensAsync(
            new()
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = settings.ServiceClientId!,
                ["client_secret"] = settings.ServiceClientSecret!
            },
            cancellationToken);
        await output.WriteLineAsync($"Client Credentials: issued. {Describe(tokens.AccessToken)}");
        return tokens;
    }

    private static string CreateRandom() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private static string? ReadQuery(Uri location, string name) =>
        location.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .Where(pair => pair.Length == 2 && pair[0] == name)
            .Select(pair => Uri.UnescapeDataString(pair[1]))
            .FirstOrDefault();

    // Prints who the token is for. The token itself is a credential and is not printed.
    private static string Describe(string accessToken)
    {
        using var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(accessToken.Split('.')[1]));
        string Read(string name) =>
            claims.RootElement.TryGetProperty(name, out var value) ? value.ToString() : "-";

        return $"sub={Read("sub")} aud={Read("aud")} role={Read("role")}";
    }

    private async Task<string> FindEndpointAsync(string name, CancellationToken cancellationToken)
    {
        var address = new Uri(settings.Authority, ".well-known/openid-configuration");
        using var document = JsonDocument.Parse(await http.GetStringAsync(address, cancellationToken));
        return document.RootElement.GetProperty(name).GetString()!;
    }

    private async Task<SampleTokens> RequestTokensAsync(
        Dictionary<string, string> fields, CancellationToken cancellationToken)
    {
        var endpoint = await FindEndpointAsync("token_endpoint", cancellationToken);
        using var content = new FormUrlEncodedContent(fields);
        using var response = await http.PostAsync(endpoint, content, cancellationToken);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Token request refused: {body.RootElement}");
        }

        return new SampleTokens(
            body.RootElement.GetProperty("access_token").GetString()!,
            body.RootElement.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : null);
    }
}
