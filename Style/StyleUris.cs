using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Uris;

namespace HyperText.Style;

// The meaning of relative URIs in style sheets.
internal static class StyleUris
{
    // The result is null if the URI is not valid.
    public static string? Resolve(Document document, CssUrlValue url)
    {
        // A URI in a file relates to the file.
        return url.BaseUri is null
            ? document.ResolveUri(url.Uri)?.Href
            : WebUri.Parse(url.Uri, WebUri.Parse(url.BaseUri))?.Href;
    }
}
