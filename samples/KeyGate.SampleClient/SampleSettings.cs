namespace KeyGate.SampleClient;

/// <summary>What a client needs to know. The secret comes from the environment, never from a file.</summary>
public sealed record SampleSettings(
    Uri Authority,
    string ClientId,
    Uri RedirectUri,
    string? ServiceClientId = null,
    string? ServiceClientSecret = null)
{
    public static SampleSettings ReadFromEnvironment() => new(
        new Uri(Read("KEYGATE_AUTHORITY") ?? "https://localhost:7001"),
        Read("KEYGATE_CLIENT_ID") ?? "sample-console",
        new Uri(Read("KEYGATE_REDIRECT_URI") ?? "http://localhost:7890/callback"),
        Read("KEYGATE_SERVICE_CLIENT_ID"),
        Read("KEYGATE_SERVICE_CLIENT_SECRET"));

    private static string? Read(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : null;
}
