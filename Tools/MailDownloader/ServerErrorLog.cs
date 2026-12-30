using System;
using System.Text;
using MailKit;

namespace HyperText.MailDownloader;

// A server that ends the connection says why in a BYE line, and MailKit does not pass that text on. Only
// that line is kept, so neither the access token nor any mail is recorded.
internal sealed class ServerErrorLog : IProtocolLogger
{
    private static ReadOnlySpan<byte> GoodbyePrefix => "* BYE "u8;

    public string LastError { get; private set; } = "";

    public IAuthenticationSecretDetector? AuthenticationSecretDetector { get; set; }

    public void LogConnect(Uri uri)
    {
    }

    public void LogClient(byte[] buffer, int offset, int count)
    {
    }

    public void LogServer(byte[] buffer, int offset, int count)
    {
        var received = buffer.AsSpan(offset, count);
        if (received.StartsWith(GoodbyePrefix))
        {
            var lineLength = received.IndexOf((byte)'\n');
            var line = lineLength < 0
                ? received
                : received[..lineLength];
            LastError = Encoding.UTF8.GetString(line[GoodbyePrefix.Length..]).Trim();
        }
    }

    public void Dispose()
    {
    }
}
