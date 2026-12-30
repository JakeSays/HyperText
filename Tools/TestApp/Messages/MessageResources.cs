using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Painting.Loading;
using MimeKit;

namespace HyperText.TestApp.Messages;

// Hands out the files that a message contains. Files from the internet need the permission of the user.
internal sealed class MessageResources : ResourceProvider
{
    private const string ContentScheme = "cid";
    private const long MaximumFileSize = 50_000_000;

    private static readonly HttpClient Client = CreateClient();

    private readonly OpenedMessage _message;
    private int _blockedCount;

    // Whether the user has allowed files from the internet for this message.
    public bool AllowsRemoteFiles { get; set; }

    // The number of files that the user could still allow
    public int BlockedCount => _blockedCount;

    public MessageResources(OpenedMessage message)
    {
        _message = message;
    }

    // The next requests count again.
    public void Reset()
    {
        _blockedCount = 0;
    }

    public override async Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(request.Address, UriKind.Absolute, out var address))
        {
            return null;
        }

        if (address.Scheme == ContentScheme)
        {
            return FindPart(address);
        }

        if (address.IsFile)
        {
            // Only a page from the disk can refer to other files there. A message must never do so.
            return _message.Mail is null && File.Exists(address.LocalPath)
                ? new ResourceContent(await File.ReadAllBytesAsync(address.LocalPath, cancellationToken))
                : null;
        }

        if (address.Scheme is not ("http" or "https"))
        {
            return null;
        }

        if (!AllowsRemoteFiles)
        {
            Interlocked.Increment(ref _blockedCount);
            return ResourceContent.NotDownloaded;
        }

        using var response = await Client.GetAsync(address, cancellationToken);
        return response.IsSuccessStatusCode
            ? new ResourceContent(await response.Content.ReadAsByteArrayAsync(cancellationToken), response.Content.Headers.ContentType?.CharSet)
            : null;
    }

    // The name in the request is the same as in other programs, so that the user stays anonymous.
    private static HttpClient CreateClient()
    {
        const int TimeoutSeconds = 30;
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(TimeoutSeconds), MaxResponseContentBufferSize = MaximumFileSize };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
        return client;
    }

    private ResourceContent? FindPart(Uri address)
    {
        var name = Uri.UnescapeDataString(address.OriginalString[(ContentScheme.Length + 1)..]);
        foreach (var entity in _message.Mail?.BodyParts ?? [])
        {
            if (entity is MimePart { Content: { } content } part && part.ContentId == name)
            {
                using var bytes = new MemoryStream();
                content.DecodeTo(bytes);
                return new ResourceContent(bytes.ToArray(), part.ContentType.Charset);
            }
        }

        return null;
    }
}
