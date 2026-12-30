using System;
using HyperText.Dom.Addresses;

namespace HyperText.Painting.Loading;

// The address of a document, which an application supplies as text
internal static class DocumentAddress
{
    // An absolute address in its usual form
    public static string? Normalize(string? address)
    {
        return address is null
            ? null
            : WebAddress.Parse(address)?.Href ?? throw new ArgumentException($"'{address}' is not an absolute address.", nameof(address));
    }
}
