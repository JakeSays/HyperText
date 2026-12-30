using System;
using System.Collections.Generic;
using System.Threading;
using HyperText.Dom.Addresses;

namespace HyperText.Painting.Fonts.Web;

// The font files of a document. The store never loads anything: it lists the addresses that are missing, and the host adds them.
internal sealed class WebFontStore
{
    private readonly long _maximumSize;
    private readonly int _maximumVariantCount;

    // The host can add a font while another thread still creates the layout.
    private readonly Lock _lock = new();

    // A file is null if the host does not deliver it, or if it is damaged.
    private readonly Dictionary<string, WebFontFile?> _files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WebFontRequest> _requests = new(StringComparer.Ordinal);

    // The fonts that the host loads at the moment
    private readonly HashSet<string> _pendingAddresses = new(StringComparer.Ordinal);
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
    public bool Find(string address, out WebFontFile? file)
    {
        lock (_lock)
        {
            if (_files.TryGetValue(address, out file))
            {
                return true;
            }

            if (!DataAddress.IsData(address))
            {
                return IsBlocking;
            }

            file = DataAddress.FindContent(address) is { } content
                ? Read(content)
                : null;
            _files.Add(address, file);
            return true;
        }
    }

    public void Request(WebFontRequest request)
    {
        lock (_lock)
        {
            if (!_files.ContainsKey(request.Address) && !_pendingAddresses.Contains(request.Address))
            {
                _requests.TryAdd(request.Address, request);
            }
        }
    }

    // Adds a file that the host has loaded. The address has to be that of the request.
    public void Add(string address, ReadOnlyMemory<byte> content)
    {
        SetFile(address, Read(content));
    }

    // The text then uses the next address of the same font, or another font.
    public void AddFailure(string address)
    {
        SetFile(address, null);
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
            foreach (var (address, file) in files)
            {
                if (file is not null)
                {
                    _files.TryAdd(address, file);
                }
            }

            _changeCount++;
        }
    }

    // Returns the fonts that the host still has to deliver. Each one appears only once until the host reports its result.
    public List<WebFontRequest> DequeueRequests()
    {
        lock (_lock)
        {
            var requests = new List<WebFontRequest>(_requests.Values);
            _pendingAddresses.UnionWith(_requests.Keys);
            _requests.Clear();
            return requests;
        }
    }

    // Removes all fonts that were not available, so that the document requests them again.
    public void ForgetFailures()
    {
        lock (_lock)
        {
            foreach (var (address, file) in _files)
            {
                if (file is null)
                {
                    _files.Remove(address);
                }
            }

            _changeCount++;
        }
    }

    private WebFontFile? Read(ReadOnlyMemory<byte> content)
    {
        return WebFontFile.Read(content, _maximumSize, _maximumVariantCount);
    }

    private void SetFile(string address, WebFontFile? file)
    {
        lock (_lock)
        {
            _files[address] = file;
            _requests.Remove(address);
            _pendingAddresses.Remove(address);
            _changeCount++;
        }
    }
}
