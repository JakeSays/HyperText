using System;

namespace HyperText.Dom;

// The rules of the HTML and DOM Standards for the names of custom elements, such as "my-button".
internal static class CustomElementName
{
    public static bool IsValid(string name)
    {
        return name is [>= 'a' and <= 'z', ..]
            && name.Contains('-')
            && !name.AsSpan().ContainsAnyInRange('A', 'Z')
            && !name.AsSpan().ContainsAny("\0 \t\n\f\r/>")
            && !IsReserved(name);
    }

    // SVG and MathML already use these.
    private static bool IsReserved(string name)
    {
        return name is "annotation-xml" or "color-profile" or "font-face" or "font-face-src" or "font-face-uri" or "font-face-format" or "font-face-name" or "missing-glyph";
    }
}
