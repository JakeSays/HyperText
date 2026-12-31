using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using MailKit.Security;

namespace HyperText.MailDownloader;

// The provider sends the browser back to a port on this computer when the sign-in is finished.
internal sealed class AuthorizationCodeReceiver : IDisposable
{
    private readonly HttpListener _listener = new();

    public string RedirectUri { get; }

    public AuthorizationCodeReceiver(string host)
    {
        RedirectUri = $"http://{host}:{FindFreePort()}";
        _listener.Prefixes.Add($"{RedirectUri}/");
        _listener.Start();
    }

    public async Task<string> WaitForCode(string state)
    {
        while (true)
        {
            var context = await _listener.GetContextAsync();
            var query = context.Request.QueryString;

            // Browsers also request an icon, and any web page or local program can send a request
            // here.
            if (query["state"] != state)
            {
                await Respond(context, HttpStatusCode.NotFound, "Not found.");
                continue;
            }

            var code = query["code"];
            if (code is null)
            {
                await Respond(context, HttpStatusCode.OK, "The sign-in did not succeed. You can close this tab.");
                throw new AuthenticationException(DescribeRefusal(query["error"], query["error_description"]));
            }

            await Respond(context, HttpStatusCode.OK, "You are signed in. You can close this tab.");
            return code;
        }
    }

    public void Dispose()
    {
        _listener.Close();
    }

    private static string DescribeRefusal(string? error, string? description)
    {
        return error is null
            ? "No authorization code was sent."
            : $"{error} {description}".Trim();
    }

    private static int FindFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task Respond(HttpListenerContext context, HttpStatusCode status, string text)
    {
        var body = Encoding.UTF8.GetBytes(text);
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.ContentLength64 = body.Length;
        await context.Response.OutputStream.WriteAsync(body);
        context.Response.Close();
    }
}
