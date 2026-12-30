using System;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;

namespace HyperText.MailDownloader;

internal static class FailureReason
{
    // MailKit's message only says which command failed. The server's own text says why.
    public static string GetText(Exception exception)
    {
        return exception is ImapCommandException { ResponseText.Length: > 0 } commandException
            ? commandException.ResponseText
            : exception.Message;
    }

    public static bool IsExpected(Exception exception)
    {
        return exception is ProtocolException
            or CommandException
            or ServiceNotConnectedException
            or ServiceNotAuthenticatedException
            or SslHandshakeException
            or SocketException
            or IOException
            or HttpRequestException
            or JsonException
            or OperationCanceledException
            or TimeoutException
            or UnauthorizedAccessException;
    }
}
