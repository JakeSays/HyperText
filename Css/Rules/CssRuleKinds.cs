using System;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Finds the kind of a rule by the name after "@".
internal static class CssRuleKinds
{
    private const int MaximumLength = 19;

    // The case does not matter. The result is null for an unknown rule.
    public static CssRuleKind? Find(ReadOnlySpan<char> name)
    {
        if (name.Length > MaximumLength)
        {
            return null;
        }

        Span<char> lowercaseName = stackalloc char[MaximumLength];
        CssCharacters.ToLowercase(name, lowercaseName);
        return lowercaseName[..name.Length] switch
        {
            "media" => CssRuleKind.Media,
            "font-face" => CssRuleKind.FontFace,
            "import" => CssRuleKind.Import,
            "keyframes" or "-webkit-keyframes" => CssRuleKind.Keyframes,
            "supports" => CssRuleKind.Supports,
            "layer" => CssRuleKind.Layer,
            "charset" => CssRuleKind.Charset,
            "namespace" => CssRuleKind.Namespace,
            "page" => CssRuleKind.Page,
            "container" => CssRuleKind.Container,
            "scope" => CssRuleKind.Scope,
            "starting-style" => CssRuleKind.StartingStyle,
            "counter-style" => CssRuleKind.CounterStyle,
            "property" => CssRuleKind.Property,
            "font-palette-values" => CssRuleKind.FontPaletteValues,
            "font-feature-values" => CssRuleKind.FontFeatureValues,
            "position-try" => CssRuleKind.PositionTry,
            "view-transition" => CssRuleKind.ViewTransition,
            "function" => CssRuleKind.Function,
            "annotation" or "character-variant" or "ornaments" or "stylistic" or "styleset" or "swash" => CssRuleKind.FontFeatures,
            "top-left-corner" or "top-left" or "top-center" or "top-right" or "top-right-corner" => CssRuleKind.PageMargin,
            "bottom-left-corner" or "bottom-left" or "bottom-center" or "bottom-right" or "bottom-right-corner" => CssRuleKind.PageMargin,
            "left-top" or "left-middle" or "left-bottom" or "right-top" or "right-middle" or "right-bottom" => CssRuleKind.PageMargin,
            _ => null,
        };
    }

    // Whether the block of the rule contains descriptors instead of properties
    public static bool HasDescriptors(CssRuleKind kind)
    {
        return kind is
            CssRuleKind.FontFace or
            CssRuleKind.FontPaletteValues or
            CssRuleKind.CounterStyle or
            CssRuleKind.Property or
            CssRuleKind.ViewTransition or
            CssRuleKind.Function;
    }
}
