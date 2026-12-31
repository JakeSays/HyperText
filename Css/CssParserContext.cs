using HyperText.Css.Properties;

namespace HyperText.Css;

// What the parser has to know about the document that the CSS is for.
internal sealed class CssParserContext
{
    public static readonly CssParserContext Default = new(true, false, CssParserOptions.Default);

    // In HTML, the names of elements and attributes ignore the case.
    public bool IsHtmlDocument { get; }

    // Old pages leave out units and the "#" of colors.
    public bool IsQuirksMode { get; }

    public CssParserOptions Options { get; }

    // The URI of the file that contains the CSS, or null if the CSS is a part of the document.
    public string? BaseUri { get; }

    // Where the values of properties are.
    public CssValueMode ValueMode { get; }

    // If the mode of the values is missing, the values are in a style sheet or in an attribute
    // "style" of the document.
    public CssParserContext(
        bool isHtmlDocument,
        bool isQuirksMode,
        CssParserOptions options,
        string? baseUri = null,
        CssValueMode? valueMode = null)
    {
        IsHtmlDocument = isHtmlDocument;
        IsQuirksMode = isQuirksMode;
        Options = options;
        BaseUri = baseUri;
        var documentMode = isQuirksMode
            ? CssValueMode.Quirks
            : CssValueMode.Standard;
        ValueMode = valueMode ?? documentMode;
    }

    public CssParserContext WithBaseUri(string uri)
    {
        return new CssParserContext(IsHtmlDocument, IsQuirksMode, Options, uri, ValueMode);
    }
}
