using System.Diagnostics;
using System.Net;
using System.Text;

namespace KeyGate.SampleClient;

/// <summary>Opens the system browser and waits for the redirect on a local port, as a native application does.</summary>
public static class LoopbackBrowser
{
    public static async Task<Uri> SignInAsync(
        Uri redirectUri, Uri authorizeUrl, TextWriter output, CancellationToken cancellationToken)
    {
        using var listener = new HttpListener();
        listener.Prefixes.Add($"{redirectUri.GetLeftPart(UriPartial.Authority)}/");
        listener.Start();

        await output.WriteLineAsync($"Sign in at:\n{authorizeUrl.AbsoluteUri}");
        Process.Start(new ProcessStartInfo(authorizeUrl.AbsoluteUri) { UseShellExecute = true });

        while (true)
        {
            var context = await listener.GetContextAsync().WaitAsync(cancellationToken);
            var isCallback = context.Request.Url?.AbsolutePath == redirectUri.AbsolutePath;
            await AnswerAsync(context.Response, isCallback, cancellationToken);
            if (isCallback)
            {
                return context.Request.Url!;
            }
        }
    }

    private static async Task AnswerAsync(
        HttpListenerResponse response, bool isCallback, CancellationToken cancellationToken)
    {
        response.StatusCode = isCallback ? 200 : 404;
        response.ContentType = "text/plain; charset=utf-8";
        var text = isCallback ? "Pode fechar esta janela e voltar ao console." : "";
        await response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
        response.Close();
    }
}
