using System;
using System.IO;

namespace Std.Html.MailDownloader;

internal sealed class ServerClosedException : IOException
{
    public ServerClosedException(string reason, Exception innerException)
        : base(reason, innerException)
    {
    }
}
