using System.Net;

namespace RainShineStoreMobile.Platforms.Windows;

/// <summary>
/// Stands in for <see cref="WebAuthenticator"/> on Windows, which MAUI does not
/// implement on this platform ("This implementation of WebAuthenticator does
/// not support windows"). Follows the RFC 8252 "loopback interceptor" pattern
/// for native/desktop OAuth clients: opens the system browser to the OIDC
/// authorize URL, listens on <see cref="Configuration.AppSettings.WindowsLoopbackRedirectUri"/>
/// for the redirect, and returns the query-string parameters (code/state/error)
/// once the browser hits it.
/// </summary>
internal static class WindowsLoopbackAuthenticator
{
    public static async Task<IReadOnlyDictionary<string, string>> AuthenticateAsync(
        Uri authorizeUrl, string redirectUri, CancellationToken ct = default)
    {
        var prefix = redirectUri.EndsWith('/') ? redirectUri : redirectUri + "/";

        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        try
        {
            await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(authorizeUrl);

            using var registration = ct.Register(listener.Stop);
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception) when (ct.IsCancellationRequested)
            {
                throw new OperationCanceledException(ct);
            }

            var query = context.Request.QueryString;
            var result = query.AllKeys
                .Where(k => k is not null)
                .ToDictionary(k => k!, k => query[k] ?? string.Empty);

            const string html = """
                <html><head><title>RainShine Store</title></head>
                <body style="font-family: sans-serif; text-align: center; margin-top: 3em;">
                <h2>Signed in</h2><p>You can close this window and return to the app.</p>
                </body></html>
                """;
            var buffer = System.Text.Encoding.UTF8.GetBytes(html);
            context.Response.ContentType = "text/html";
            context.Response.ContentLength64 = buffer.Length;
            await context.Response.OutputStream.WriteAsync(buffer, ct);
            context.Response.Close();

            return result;
        }
        finally
        {
            listener.Stop();
        }
    }
}
