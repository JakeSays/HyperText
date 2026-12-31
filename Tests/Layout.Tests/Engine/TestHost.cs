using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Layout.Loading;

namespace HyperText.Layout.Tests.Engine;

// An application whose files the tests define. It stores all calls.
internal sealed class TestHost : LayoutEngineHost
{
    private readonly Dictionary<string, ResourceContent> _files = [];

    // The requests in the order of the calls, for example "Image https://example.com/a.png"
    public List<string> Requests { get; } = [];

    public List<ResourceRequest> RequestDetails { get; } = [];

    // The images whose size or transparency the engine needed
    public List<string> SizeCalls { get; } = [];

    public List<string> AlphaCalls { get; } = [];

    // A task that all files wait for, or null
    public Task? Delay { get; set; }

    public CancellationToken LastToken { get; private set; }

    public Func<string, bool>? FindSupport { get; set; }

    public Func<ReadOnlyMemory<byte>, Size?>? FindSize { get; set; }

    public Func<Size, byte[]?>? FindAlpha { get; set; }

    // Whether all methods fail
    public bool Fails { get; set; }

    public void Add(string uri, byte[] file)
    {
        _files[uri] = new ResourceContent(file);
    }

    public void Add(string uri, string text)
    {
        Add(uri, Encoding.UTF8.GetBytes(text));
    }

    public void Add(string uri, ResourceContent content)
    {
        _files[uri] = content;
    }

    protected internal override async Task<ResourceContent?> LoadResource(ResourceRequest request, CancellationToken cancellationToken)
    {
        Requests.Add($"{request.Kind} {request.ResolvedUri}");
        RequestDetails.Add(request);
        LastToken = cancellationToken;
        ThrowIfFailing();
        if (Delay is not null)
        {
            await Delay;
        }

        return _files.GetValueOrDefault(request.ResolvedUri);
    }

    protected internal override bool SupportsImageFormat(string mediaType)
    {
        ThrowIfFailing();
        return FindSupport?.Invoke(mediaType) ?? base.SupportsImageFormat(mediaType);
    }

    protected internal override Size? FindImageSize(string uri, ReadOnlyMemory<byte> file)
    {
        SizeCalls.Add(uri);
        ThrowIfFailing();
        return FindSize?.Invoke(file);
    }

    protected internal override byte[]? DecodeAlpha(string uri, ReadOnlyMemory<byte> file, Size size)
    {
        AlphaCalls.Add($"{uri} {size.Width} x {size.Height}");
        ThrowIfFailing();
        return FindAlpha?.Invoke(size);
    }

    private void ThrowIfFailing()
    {
        if (Fails)
        {
            throw new InvalidOperationException("The application has an error.");
        }
    }
}
