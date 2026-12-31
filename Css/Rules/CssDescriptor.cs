namespace HyperText.Css.Rules;

// The parts of rules that do not apply to elements. Some have the name of a property, but support
// other values.
internal enum CssDescriptor : byte
{
    // A name that starts with "--".
    Custom,

    AdditiveSymbols,
    AscentOverride,
    BasePalette,
    DescentOverride,
    Fallback,
    FontDisplay,
    FontFamily,
    FontFeatureSettings,
    FontStretch,
    FontStyle,
    FontVariant,
    FontVariationSettings,
    FontWeight,
    Inherits,
    InitialValue,
    LineGapOverride,
    Navigation,
    Negative,
    OverrideColors,
    Pad,
    Prefix,
    Range,
    Result,
    SizeAdjust,
    SpeakAs,
    Src,
    Suffix,
    Symbols,
    Syntax,
    System,
    Types,
    UnicodeRange,
}
