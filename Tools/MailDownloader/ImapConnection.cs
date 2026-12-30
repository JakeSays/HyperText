using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;

namespace HyperText.MailDownloader;

// One signed-in connection. It opens folders read-only, so nothing on the server changes.
internal sealed class ImapConnection : IDisposable
{
    private readonly ServerErrorLog _errorLog;

    private IMailFolder? _openFolder;

    public ImapClient Client { get; }

    // The reason the server gave for ending the connection, or an empty text.
    public string ServerError => _errorLog.LastError;

    public ImapConnection()
    {
        _errorLog = new ServerErrorLog();
        Client = new ImapClient(_errorLog);
    }

    public async Task SignIn(MailProvider provider, string emailAddress, string accessToken)
    {
        await Client.ConnectAsync(provider.Host, provider.Port, provider.Security, CancellationToken.None);
        var credentials = new SaslMechanismOAuth2(emailAddress, accessToken);
        await Client.AuthenticateAsync(credentials, CancellationToken.None);
    }

    public async Task<IMailFolder> OpenFolder(string name)
    {
        if (_openFolder?.FullName != name)
        {
            var folder = await Client.GetFolderAsync(name, CancellationToken.None);
            await folder.OpenAsync(FolderAccess.ReadOnly, CancellationToken.None);
            _openFolder = folder;
        }

        return _openFolder;
    }

    public async Task SignOut()
    {
        await Client.DisconnectAsync(true, CancellationToken.None);
    }

    public void Dispose()
    {
        Client.Dispose();
        _errorLog.Dispose();
    }
}
