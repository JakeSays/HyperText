using System;
using System.Collections.Generic;
using System.Threading;
using HyperText.Dom.Uris;
using HyperText.Layout.Loading;

namespace HyperText.Fonts.Web;

// The font files of a document. The store never loads anything: it lists the URIs that are missing,
// and the host adds them.
internal sealed class WebFontStore
{
    private readonly long _maximumSize;
    private readonly int _maximumVariantCount;

    // The host can add a font while another thread still creates the layout.
    private readonly Lock _lock = new();

    // A file is null if the host does not deliver it, or if it is damaged.
    private readonly Dictionary<string, WebFontFile?> _files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ResourceRequest> _requests = new(StringComparer.Ordinal);

    // The fonts that the host loads at the moment
    private readonly HashSet<string> _pendingUris = new(StringComparer.Ordinal);
    private int _changeCount;

    // Whether a font that the host has not added yet counts as missing.
    public bool IsBlocking { get; set; }

    // Changes whenever the text can need other fonts.
    public int ChangeCount => Volatile.Read(ref _changeCount);

    // The fonts of the system in other forms, which only this document needs
    public InstalledFontVariants InstalledFonts { get; }

    // The size of a file is that after the decompression.
    public WebFontStore(long maximumSize, int maximumVariantCount)
    {
        _maximumSize = maximumSize;
        _maximumVariantCount = maximumVariantCount;
        InstalledFonts = new InstalledFontVariants(maximumVariantCount);
    }

    // Finds a file. The result is false if the host still has to deliver it.
    public bool Find(string uri, out WebFontFile? file)
    {
        lock (_lock)
        {
            if (_files.TryGetValue(uri, out file))
            {
                return true;
            }

            if (!DataUri.IsData(uri))
            {
                return IsBlocking;
            }

            file = DataUri.FindContent(uri) is { } content
                ? Read(content)
                : null;
            _files.Add(uri, file);
            return true;
        }
    }

    public void Request(ResourceRequest request)
    {
        lock (_lock)
        {
            if (!_files.ContainsKey(request.ResolvedUri) && !_pendingUris.Contains(request.ResolvedUri))
            {
                _requests.TryAdd(request.ResolvedUri, request);
            }
        }
    }

    // Adds a file that the host has loaded. The URI has to be that of the request.
    public void Add(string uri, ReadOnlyMemory<byte> content)
    {
        SetFile(uri, Read(content));
    }

    // The text then uses the next URI of the same font, or another font.
    public void AddFailure(string uri)
    {
        SetFile(uri, null);
    }

    // Uses the files of another store that are there already.
    public void CopyFiles(WebFontStore other)
    {
        var files = new List<KeyValuePair<string, WebFontFile?>>();
        lock (other._lock)
        {
            files.AddRange(other._files);
        }

        lock (_lock)
        {
            foreach (var (uri, file) in files)
            {
                if (file is not null)
                {
                    _files.TryAdd(uri, file);
                }
            }

            _changeCount++;
        }
    }

    // Returns the fonts that the host still has to deliver. Each one appears only once until the
    // host reports its result.
    public List<ResourceRequest> DequeueRequests()
    {
        lock (_lock)
        {
            var requests = new List<ResourceRequest>(_requests.Values);
            _pendingUris.UnionWith(_requests.Keys);
            _requests.Clear();
            return requests;
        }
    }

    // Removes all fonts that were not available, so that the document requests them again.
    public void ForgetFailures()
    {
        lock (_lock)
        {
            foreach (var (uri, file) in _files)
            {
                if (file is null)
                {
                    _files.Remove(uri);
                }
            }

            _changeCount++;
        }
    }

    private WebFontFile? Read(ReadOnlyMemory<byte> content)
    {
        return WebFontFile.Read(content, _maximumSize, _maximumVariantCount);
    }

    private void SetFile(string uri, WebFontFile? file)
    {
        lock (_lock)
        {
            _files[uri] = file;
            _requests.Remove(uri);
            _pendingUris.Remove(uri);
            _changeCount++;
        }
    }
}
