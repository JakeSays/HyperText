using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A URI such as "url(image.png)", with the options for its request. The parser does not resolve or
// load it.
internal sealed class CssUrlValue : CssValue
{
    // The URI in the source, which can be relative to the style sheet.
    public string Uri { get; }

    // The URI of the style sheet, or null if the URI relates to the document.
    public string? BaseUri { get; }

    public CssUrlOptions? Options { get; }

    // Whether the URI refers to a part of the same document, such as "#gradient".
    public bool IsLocal => Uri.StartsWith('#');

    public CssUrlValue(string uri, string? baseUri = null, CssUrlOptions? options = null)
    {
        Uri = uri;
        BaseUri = baseUri;
        Options = options;
    }

    // The computed URI is absolute.
    public override CssValue Compute(CssValueContext context)
    {
        return IsLocal || context.FindUri(this) is not { } uri || uri == Uri
            ? this
            : new CssUrlValue(uri, null, Options);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("url(");
        CssTextFormat.AppendString(output, Uri);
        Options?.AppendTo(output);
        output.Append(')');
    }
}
