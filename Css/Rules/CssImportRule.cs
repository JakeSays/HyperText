using HyperText.Css.Conditions;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// Refers to another style sheet: "@import url(print.css) layer(print) print;". The parser does not load it.
internal sealed class CssImportRule : CssRule
{
    public CssUrlValue Address { get; }

    // The layer for the rules of the other style sheet. It is null if the rules do not belong to a layer, and empty if the
    // layer does not have a name.
    public string? Layer { get; }

    // The text of the function "supports()", and whether it is true.
    public string? Condition { get; }

    public bool IsSupported { get; }

    public CssMediaQueryList Media { get; }

    public CssImportRule(CssSourceRange range, CssUrlValue address, string? layer, string? condition, bool isSupported, CssMediaQueryList media)
        : base(range)
    {
        Address = address;
        Layer = layer;
        Condition = condition;
        IsSupported = isSupported;
        Media = media;
    }
}
