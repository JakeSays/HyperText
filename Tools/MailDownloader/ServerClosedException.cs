using System;
using System.IO;

namespace HyperText.MailDownloader;

internal sealed class ServerClosedException : IOException
{
    public ServerClosedException(string reason, Exception innerException)
        : base(reason, innerException)
    {
    }
}
