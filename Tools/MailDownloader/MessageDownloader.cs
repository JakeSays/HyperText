using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Security;

namespace HyperText.MailDownloader;

// Finds the messages that are not saved yet and shares them out to several connections.
internal sealed class MessageDownloader
{
    private const int ProgressInterval = 250;

    private const long BytesPerMegabyte = 1024 * 1024;

    private readonly MailProvider _provider;

    private readonly DownloadOptions _options;

    private readonly MessageStore _store;

    private readonly OAuthSignIn _signIn;

    private readonly ConcurrentQueue<MessageReference> _pending = [];

    private int _savedCount;

    private int _failedCount;

    public int SavedCount => _savedCount;

    public int FailedCount => _failedCount;

    public int AlreadySavedCount { get; private set; }

    // Messages that did not fit in this run's limits.
    public int LaterCount { get; private set; }

    public bool HasPendingMessages => !_pending.IsEmpty;

    public string LastProblem { get; private set; } = "";

    public MessageDownloader(MailProvider provider, DownloadOptions options, MessageStore store, OAuthSignIn signIn)
    {
        _provider = provider;
        _options = options;
        _store = store;
        _signIn = signIn;
    }

    public async Task Download(CancellationToken stopToken)
    {
        await FindMessages();

        var workers = new List<Task>();
        for (var i = 0; i < Math.Min(_options.ConnectionCount, _pending.Count); i++)
        {
            var worker = new DownloadWorker(this, _store);
            workers.Add(worker.Run(stopToken));
        }

        await Task.WhenAll(workers);
    }

    public async Task<ImapConnection> Connect()
    {
        var accessToken = await _signIn.GetAccessToken();
        var connection = new ImapConnection();
        try
        {
            await connection.SignIn(_provider, _options.EmailAddress, accessToken);
            return connection;
        }
        catch (Exception exception)
        {
            var serverError = connection.ServerError;
            connection.Dispose();
            if (serverError != "" && exception is not AuthenticationException)
            {
                throw new ServerClosedException(serverError, exception);
            }

            throw;
        }
    }

    public bool DequeueMessage([NotNullWhen(true)] out MessageReference? message)
    {
        return _pending.TryDequeue(out message);
    }

    public void PutBack(MessageReference message)
    {
        _pending.Enqueue(message);
    }

    public void ReportSaved()
    {
        var savedCount = Interlocked.Increment(ref _savedCount);
        if (savedCount % ProgressInterval == 0)
        {
            Console.WriteLine($"{savedCount} messages saved, {_pending.Count} to go");
        }
    }

    public void ReportRefused(MessageReference message, string reason)
    {
        Interlocked.Increment(ref _failedCount);
        LastProblem = reason;
        Console.Error.WriteLine($"The server did not deliver message {message.Name}: {reason}");
    }

    public void ReportConnectionProblem(string reason)
    {
        LastProblem = reason;
    }

    private async Task FindMessages()
    {
        Console.WriteLine("Listing the mailbox.");
        using var connection = await Connect();
        var reader = new MailboxReader(connection, _options.DayCount);
        var messages = await reader.ReadMessages();
        await connection.SignOut();

        var maximumSize = _options.MaximumMegabytes * BytesPerMegabyte;
        var plannedSize = 0L;
        foreach (var message in messages)
        {
            if (_store.Contains(message.Name))
            {
                AlreadySavedCount++;
            }
            else if (_pending.Count >= _options.MaximumMessageCount || plannedSize + message.Size > maximumSize)
            {
                LaterCount++;
            }
            else
            {
                plannedSize += message.Size;
                _pending.Enqueue(message);
            }
        }

        Console.WriteLine($"{messages.Count} messages found, {AlreadySavedCount} already saved.");
        Console.WriteLine($"Downloading {_pending.Count} messages, {plannedSize / BytesPerMegabyte} MB.");
    }
}
