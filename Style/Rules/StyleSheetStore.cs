using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Dom.Uris;

namespace HyperText.Style.Rules;

// The style sheets that a document refers to by their URI. The style engine does not load anything
// itself: the host adds the texts, and the engine reports the URIs that are missing. Only a URI
// that contains the text does not need the host.
internal sealed class StyleSheetStore
{
    private readonly CssParserContext _context;
    private readonly Dictionary<string, CssStyleSheet?> _sheets = new(StringComparer.Ordinal);

    // What the document or one of its style sheets refers to, and the host has not added yet. The
    // keys are the absolute URIs.
    public Dictionary<string, StyleSheetRequest> MissingSheets { get; } = new(StringComparer.Ordinal);

    public StyleSheetStore(CssParserContext context)
    {
        _context = context;
    }

    // Adds the content of a URI. The text is null if the host could not load it.
    public void Add(string uri, string? text)
    {
        _sheets[uri] = text is null
            ? null
            : CssStyleSheet.Parse(text, _context.WithBaseUri(uri));
        MissingSheets.Remove(uri);
    }

    // Removes everything that the host could not load, so that the document requests it again. The
    // result is true if there was something.
    public bool ForgetFailures()
    {
        var count = _sheets.Count;
        foreach (var (uri, sheet) in _sheets)
        {
            if (sheet is null)
            {
                _sheets.Remove(uri);
            }
        }

        return _sheets.Count < count;
    }

    // Uses the style sheets of another store that are there already. They never change.
    public void Copy(StyleSheetStore other)
    {
        foreach (var (uri, sheet) in other._sheets)
        {
            if (sheet is not null)
            {
                _sheets.TryAdd(uri, sheet);
                MissingSheets.Remove(uri);
            }
        }
    }

    // The text of a style sheet that is there already, or null
    public string? FindText(string uri)
    {
        return _sheets.GetValueOrDefault(uri)?.Text;
    }

    // The result is null if the content is missing. Only the host needs the first URI, which comes
    // from the document or from a style sheet.
    public CssStyleSheet? Find(string uri, string resolvedUri)
    {
        if (_sheets.TryGetValue(resolvedUri, out var sheet))
        {
            return sheet;
        }

        if (!DataUri.IsData(resolvedUri))
        {
            MissingSheets.TryAdd(resolvedUri, new StyleSheetRequest(uri, resolvedUri));
            return null;
        }

        var text = DataUri.FindContent(resolvedUri) is { } content
            ? StyleSheetDecoder.Decode(content, DataUri.FindEncoding(resolvedUri))
            : null;
        Add(resolvedUri, text);
        return _sheets[resolvedUri];
    }
}
