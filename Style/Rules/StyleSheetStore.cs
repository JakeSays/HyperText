using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Rules;

namespace Std.Html.Style.Rules;

// The style sheets that a document refers to by their address. The style engine does not load anything itself: the host adds
// the texts, and the engine reports the addresses that are missing.
internal sealed class StyleSheetStore
{
    private readonly Dictionary<string, CssStyleSheet?> _sheets = new(StringComparer.Ordinal);

    // The addresses that the document or one of its style sheets refers to, and that the host has not added yet.
    public HashSet<string> MissingAddresses { get; } = new(StringComparer.Ordinal);

    // Adds the content of an address. The text is null if the host could not load it.
    public void Add(string address, string? text, CssParserContext context)
    {
        _sheets[address] = text is null
            ? null
            : CssStyleSheet.Parse(text, context.WithBaseAddress(address));
        MissingAddresses.Remove(address);
    }

    // The result is null if the content is missing. The address is absolute.
    public CssStyleSheet? Find(string address)
    {
        if (!_sheets.TryGetValue(address, out var sheet))
        {
            MissingAddresses.Add(address);
        }

        return sheet;
    }
}
