using System;
using HyperText.Dom.Uris;

namespace HyperText.Painting.Loading;

// The URI of a document, which an application supplies as text
internal static class DocumentUri
{
    // An absolute URI in its usual form
    public static string? Normalize(string? uri)
    {
        return uri is null
            ? null
            : WebUri.Parse(uri)?.Href ?? throw new ArgumentException($"'{uri}' is not an absolute URI.", nameof(uri));
    }
}
