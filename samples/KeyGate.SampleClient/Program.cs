using KeyGate.SampleClient;

var settings = SampleSettings.ReadFromEnvironment();
using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
using var http = new HttpClient();
var flow = new SampleFlow(http, settings, Console.Out);

var tokens = await flow.SignInAsync(
    (url, cancellationToken) => LoopbackBrowser.SignInAsync(settings.RedirectUri, url, Console.Out, cancellationToken),
    timeout.Token);
if (tokens.RefreshToken is not null)
{
    tokens = await flow.RefreshAsync(tokens.RefreshToken, timeout.Token);
}

if (settings.ServiceClientId is not null && settings.ServiceClientSecret is not null)
{
    await flow.RequestServiceTokenAsync(timeout.Token);
}
else
{
    Console.WriteLine(
        "Client Credentials: skipped, set KEYGATE_SERVICE_CLIENT_ID and KEYGATE_SERVICE_CLIENT_SECRET.");
}

// For calling the administrative API by hand. The token is a password until it expires.
if (args.Contains("--print-access-token"))
{
    Console.WriteLine(tokens.AccessToken);
}
