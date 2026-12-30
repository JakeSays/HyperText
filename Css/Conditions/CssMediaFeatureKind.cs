namespace HyperText.Css.Conditions;

// The type of the value that a feature has.
internal enum CssMediaFeatureKind : byte
{
    Keyword,
    Length,
    Integer,
    Number,

    // Two numbers with a slash between them, such as "16 / 9".
    Ratio,
    Resolution,

    // The number 0 or 1.
    Flag,

    // The name of an alternative position. It can also be a keyword or an area.
    Fallback,
}
