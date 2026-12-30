using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Dom.Addresses;

namespace HyperText.Style.Rules;

// The style sheets that a document refers to by their address. The style engine does not load anything itself: the host adds
// the texts, and the engine reports the addresses that are missing. Only an address that contains the text does not need the host.
internal sealed class StyleSheetStore
{
    private readonly CssParserContext _context;
    private readonly Dictionary<string, CssStyleSheet?> _sheets = new(StringComparer.Ordinal);

    // The addresses that the document or one of its style sheets refers to, and that the host has not added yet.
    public HashSet<string> MissingAddresses { get; } = new(StringComparer.Ordinal);

    public StyleSheetStore(CssParserContext context)
    {
        _context = context;
    }

    // Adds the content of an address. The text is null if the host could not load it.
    public void Add(string address, string? text)
    {
        _sheets[address] = text is null
            ? null
            : CssStyleSheet.Parse(text, _context.WithBaseAddress(address));
        MissingAddresses.Remove(address);
    }

    // Uses the style sheets of another store that are there already. They never change.
    public void Copy(StyleSheetStore other)
    {
        foreach (var (address, sheet) in other._sheets)
        {
            if (sheet is not null)
            {
                _sheets.TryAdd(address, sheet);
                MissingAddresses.Remove(address);
            }
        }
    }

    // The text of a style sheet that is there already, or null
    public string? FindText(string address)
    {
        return _sheets.GetValueOrDefault(address)?.Text;
    }

    // The result is null if the content is missing. The address is absolute.
    public CssStyleSheet? Find(string address)
    {
        if (_sheets.TryGetValue(address, out var sheet))
        {
            return sheet;
        }

        if (!DataAddress.IsData(address))
        {
            MissingAddresses.Add(address);
            return null;
        }

        var text = DataAddress.FindContent(address) is { } content
            ? StyleSheetDecoder.Decode(content, DataAddress.FindCharset(address))
            : null;
        Add(address, text);
        return _sheets[address];
    }
}
