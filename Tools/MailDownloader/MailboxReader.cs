using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;

namespace HyperText.MailDownloader;

// Lists the messages in the mailbox, except spam and trash.
internal sealed class MailboxReader
{
    private const int FolderHashLength = 8;

    private const FolderAttributes SkippedFolders = FolderAttributes.NoSelect
        | FolderAttributes.NonExistent
        | FolderAttributes.Junk
        | FolderAttributes.Trash;

    private readonly ImapConnection _connection;

    private readonly int? _dayCount;

    private readonly HashSet<string> _names = [];

    private bool IsGmail => _connection.Client.Capabilities.Contains(ImapCapability.GMailExt1);

    public MailboxReader(ImapConnection connection, int? dayCount)
    {
        _connection = connection;
        _dayCount = dayCount;
    }

    public async Task<List<MessageReference>> ReadMessages()
    {
        var messages = new List<MessageReference>();
        foreach (var folderName in await FindFolders())
        {
            await ReadFolder(folderName, messages);
        }

        return messages;
    }

    private async Task<List<string>> FindFolders()
    {
        // Gmail has every message in this folder once, and again in the folder of each of its
        // labels.
        if (IsGmail && _connection.Client.GetFolder(SpecialFolder.All) is { } allMail)
        {
            return [allMail.FullName];
        }

        var folderNames = new List<string>();
        foreach (var folderNamespace in _connection.Client.PersonalNamespaces)
        {
            foreach (var folder in await _connection.Client.GetFoldersAsync(folderNamespace, StatusItems.None, false, CancellationToken.None))
            {
                if ((folder.Attributes & SkippedFolders) == 0)
                {
                    folderNames.Add(folder.FullName);
                }
            }
        }

        return folderNames;
    }

    private async Task ReadFolder(string folderName, List<MessageReference> messages)
    {
        var folder = await _connection.OpenFolder(folderName);
        if (folder.Count == 0)
        {
            return;
        }

        var summaries = await FetchSummaries(folder);

        // Newest first, so a partial download has the most recent mail.
        for (var i = summaries.Count; i >= 1; i--)
        {
            var summary = summaries[i - 1];
            var name = GetName(folder, summary);
            if (_names.Add(name))
            {
                messages.Add(new MessageReference(folderName, summary.UniqueId, name, summary.Size ?? 0));
            }
        }
    }

    private async Task<IList<IMessageSummary>> FetchSummaries(IMailFolder folder)
    {
        var items = MessageSummaryItems.UniqueId | MessageSummaryItems.Size;
        if (IsGmail)
        {
            items |= MessageSummaryItems.GMailMessageId;
        }

        var request = new FetchRequest(items);
        if (_dayCount is not { } dayCount)
        {
            return await folder.FetchAsync(0, -1, request, CancellationToken.None);
        }

        // The server compares whole days by the date of arrival, and includes the first day.
        var firstDay = DateTime.Today.AddDays(-dayCount);
        var uniqueIds = await folder.SearchAsync(SearchQuery.DeliveredAfter(firstDay), CancellationToken.None);
        return uniqueIds.Count == 0
            ? []
            : await folder.FetchAsync(uniqueIds, request, CancellationToken.None);
    }

    private static string GetName(IMailFolder folder, IMessageSummary summary)
    {
        // The message has the same name over POP3, so mail from earlier runs is recognized.
        if (summary.GMailMessageId is { } gmailMessageId)
        {
            return $"GmailId{gmailMessageId:x}";
        }

        // Message numbers are unique only inside a folder.
        var folderHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(folder.FullName)));
        return $"{folderHash[..FolderHashLength]}-{folder.UidValidity}-{summary.UniqueId.Id}";
    }
}
