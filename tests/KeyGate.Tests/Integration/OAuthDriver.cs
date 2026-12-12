using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace KeyGate.Tests.Integration;

internal sealed record Pkce(string Verifier, string Challenge)
{
    public static Pkce Create()
    {
        var verifier = EncodeUrlSafe(RandomNumberGenerator.GetBytes(32));
        return new Pkce(verifier, EncodeUrlSafe(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))));
    }

    private static string EncodeUrlSafe(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

internal sealed record TokenResponse(HttpStatusCode Status, JsonElement Body)
{
    public string? Error => Read("error");

    public string AccessToken => Read("access_token")!;

    public string? RefreshToken => Read("refresh_token");

    public string? IdToken => Read("id_token");

    public static JsonElement ReadClaims(string token)
    {
        var part = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        return JsonSerializer.Deserialize<JsonElement>(
            Convert.FromBase64String(part.PadRight((part.Length + 3) / 4 * 4, '=')));
    }

    private string? Read(string name) => Body.TryGetProperty(name, out var value) ? value.GetString() : null;
}

/// <summary>Plays the browser and the client application against the real endpoints.</summary>
internal static partial class OAuthDriver
{
    public const string AllScopes = "openid email profile offline_access";

    public static string BuildAuthorizeUrl(
        string clientId, Pkce pkce, string scope, string redirectUri = KeyGateFactory.RedirectUri, string? extra = null) =>
        "/connect/authorize?response_type=code"
        + $"&client_id={clientId}&redirect_uri={Uri.EscapeDataString(redirectUri)}"
        + $"&scope={Uri.EscapeDataString(scope)}&state=xyz"
        + $"&code_challenge={pkce.Challenge}&code_challenge_method=S256{extra}";

    public static async Task<HttpResponseMessage> SubmitFormAsync(
        HttpClient browser, string url, Dictionary<string, string> fields)
    {
        var page = await browser.GetStringAsync(url);
        fields["__RequestVerificationToken"] = ReadAntiforgeryToken(page);
        return await browser.PostAsync(url, new FormUrlEncodedContent(fields));
    }

    public static string ReadAntiforgeryToken(string page) => AntiforgeryField().Match(page).Groups[1].Value;

    public static Task<HttpResponseMessage> SignInAsync(
        HttpClient browser, string loginUrl, string email, string password = KeyGateFactory.Password) =>
        SubmitFormAsync(browser, loginUrl, new() { ["Email"] = email, ["Password"] = password });

    public static Dictionary<string, string> ReadHiddenFields(string page) =>
        HiddenField().Matches(page).ToDictionary(
            match => match.Groups[1].Value, match => System.Net.WebUtility.HtmlDecode(match.Groups[2].Value));

    /// <summary>Signs in if asked and returns the code handed to the redirect URI.</summary>
    public static async Task<string> AuthorizeAsync(HttpClient browser, string authorizeUrl, string email)
    {
        var response = await browser.GetAsync(authorizeUrl);
        if (response.Headers.Location is { IsAbsoluteUri: true, AbsolutePath: "/account/login" } login)
        {
            var signedIn = await SignInAsync(browser, login.PathAndQuery, email);
            response = await browser.GetAsync(signedIn.Headers.Location);
        }

        return ReadQuery(response.Headers.Location!, "code")
            ?? throw new InvalidOperationException($"No code in {response.Headers.Location}");
    }

    public static string? ReadQuery(Uri location, string name) =>
        location.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .Where(pair => pair[0] == name)
            .Select(pair => Uri.UnescapeDataString(pair[1]))
            .FirstOrDefault();

    public static async Task<TokenResponse> RequestTokenAsync(HttpClient client, Dictionary<string, string> fields)
    {
        var response = await client.PostAsync("/connect/token", new FormUrlEncodedContent(fields));
        var body = await response.Content.ReadAsStringAsync();
        return new TokenResponse(response.StatusCode, JsonSerializer.Deserialize<JsonElement>(body));
    }

    public static Task<TokenResponse> ExchangeCodeAsync(
        HttpClient client, string clientId, string code, string verifier) =>
        RequestTokenAsync(client, new()
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["code"] = code,
            ["redirect_uri"] = KeyGateFactory.RedirectUri,
            ["code_verifier"] = verifier
        });

    public static Task<TokenResponse> RefreshAsync(HttpClient client, string clientId, string refreshToken) =>
        RequestTokenAsync(client, new()
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = clientId,
            ["refresh_token"] = refreshToken
        });

    /// <summary>The whole authorization code flow with PKCE.</summary>
    public static async Task<TokenResponse> SignInForTokensAsync(
        HttpClient browser, string clientId, string email, string scope = AllScopes)
    {
        var pkce = Pkce.Create();
        var code = await AuthorizeAsync(browser, BuildAuthorizeUrl(clientId, pkce, scope), email);
        return await ExchangeCodeAsync(browser, clientId, code, pkce.Verifier);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryField();

    [GeneratedRegex("<input(?=[^>]*type=\"hidden\")[^>]*name=\"([^\"]+)\"[^>]*value=\"([^\"]*)\"")]
    private static partial Regex HiddenField();
}
