using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit;
using MailKit.Security;

namespace HyperText.MailDownloader;

// Downloads messages over one connection, and connects again when the connection is lost.
internal sealed class DownloadWorker
{
    // After this many failures in a row the server is failing on purpose, usually because of a
    // limit.
    private const int MaximumConsecutiveFailures = 3;

    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    private readonly MessageDownloader _downloader;

    private readonly MessageStore _store;

    private int _consecutiveFailures;

    public DownloadWorker(MessageDownloader downloader, MessageStore store)
    {
        _downloader = downloader;
        _store = store;
    }

    public async Task Run(CancellationToken stopToken)
    {
        while (_downloader.HasPendingMessages && CanContinue(stopToken))
        {
            try
            {
                using var connection = await _downloader.Connect();
                await DownloadMessages(connection, stopToken);
            }
            catch (AuthenticationException exception)
            {
                // The mailbox was listed with the same token, so the server is limiting the number
                // of connections. The other workers continue.
                _downloader.ReportConnectionProblem(exception.Message);
                return;
            }
            catch (Exception exception) when (FailureReason.IsExpected(exception))
            {
                _consecutiveFailures++;
                _downloader.ReportConnectionProblem(FailureReason.GetText(exception));
                if (CanContinue(stopToken))
                {
                    await Task.Delay(ReconnectDelay * _consecutiveFailures, stopToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }
            }
        }
    }

    private async Task DownloadMessages(ImapConnection connection, CancellationToken stopToken)
    {
        while (CanContinue(stopToken) && _downloader.DequeueMessage(out var message))
        {
            try
            {
                await DownloadMessage(connection, message);
            }
            catch (Exception exception) when (connection.Client.IsConnected && exception is CommandException or MessageNotFoundException or FolderNotFoundException)
            {
                _consecutiveFailures++;
                _downloader.ReportRefused(message, FailureReason.GetText(exception));
            }
            catch (Exception exception)
            {
                _downloader.PutBack(message);
                if (connection.ServerError != "")
                {
                    throw new ServerClosedException(connection.ServerError, exception);
                }

                throw;
            }
        }

        await connection.SignOut();
    }

    private async Task DownloadMessage(ImapConnection connection, MessageReference message)
    {
        var folder = await connection.OpenFolder(message.FolderName);

        // An empty section name is the whole message. The raw bytes are kept, because the parser
        // tests need the original encoding and line breaks.
        await using var content = await folder.GetStreamAsync(message.UniqueId, "", CancellationToken.None);
        await _store.Save(message.Name, content);
        _consecutiveFailures = 0;
        _downloader.ReportSaved();
    }

    private bool CanContinue(CancellationToken stopToken)
    {
        return !stopToken.IsCancellationRequested && _consecutiveFailures < MaximumConsecutiveFailures;
    }
}
