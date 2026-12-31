namespace HyperText.Css.Conditions;

// The word in front of a media type.
internal enum CssMediaQueryKind : byte
{
    None,
    Not,

    // Hides the query from browsers that only know media types. It does not have an effect in
    // others.
    Only,
}
