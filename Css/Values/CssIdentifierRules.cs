using System;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// Which identifiers an author can choose freely.
internal static class CssIdentifierRules
{
    // The keywords that every property has.
    public static bool IsUniversalKeyword(ReadOnlySpan<char> text)
    {
        return text.Equals("inherit", StringComparison.OrdinalIgnoreCase)
            || text.Equals("initial", StringComparison.OrdinalIgnoreCase)
            || text.Equals("unset", StringComparison.OrdinalIgnoreCase)
            || text.Equals("revert", StringComparison.OrdinalIgnoreCase)
            || text.Equals("revert-layer", StringComparison.OrdinalIgnoreCase)
            || text.Equals("revert-rule", StringComparison.OrdinalIgnoreCase);
    }

    // Whether this is the name of a custom property or a custom function. The name "--" alone is
    // reserved.
    public static bool IsCustomProperty(ReadOnlySpan<char> text)
    {
        return text.Length > 2 && text.StartsWith("--");
    }

    public static bool IsCustom(in CssToken token)
    {
        return token.Kind is CssTokenKind.Identifier
            && !IsUniversalKeyword(token.Text.Span)
            && !token.Text.Span.Equals("default", StringComparison.OrdinalIgnoreCase);
    }
}
