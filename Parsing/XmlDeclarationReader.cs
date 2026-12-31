using System;

namespace HyperText.Parsing;

// Finds the encoding in an XML declaration, such as <?xml version="1.0" encoding="utf-8"?>. The
// HTML Standard allows one at the start of a page that is not XML, because some programs write it
// there.
internal static class XmlDeclarationReader
{
    private const string Start = "<?xml";
    private const string EncodingName = "encoding";

    // Each character of the markup stands for one byte.
    public static CharacterEncoding? FindEncoding(ReadOnlySpan<char> markup)
    {
        var end = markup.IndexOf('>');
        if (end < 0 || !markup.StartsWith(Start, StringComparison.Ordinal))
        {
            return null;
        }

        var declaration = markup[..end];
        var index = declaration.IndexOf(EncodingName, StringComparison.Ordinal);
        if (index < 0)
        {
            return null;
        }

        var rest = MetaCharsetAttributes.SkipSpaces(declaration[(index + EncodingName.Length)..]);
        if (rest is not ['=', ..])
        {
            return null;
        }

        rest = MetaCharsetAttributes.SkipSpaces(rest[1..]);
        if (rest is not ['"' or '\'', ..])
        {
            return null;
        }

        var length = rest[1..].IndexOf(rest[0]);
        if (length < 0)
        {
            return null;
        }

        // Unlike in a <meta> tag, spaces around the label make it invalid.
        var label = rest.Slice(1, length);
        return label.ContainsAnyInRange('\0', ' ')
            ? null
            : EncodingRegistry.FindMarkupEncoding(label);
    }
}
