namespace HyperText.Css.Values;

// How often a part of a syntax can appear: "<length>", "<length>+" or "<length>#".
internal enum CssSyntaxRepetition : byte
{
    None,
    SpaceSeparated,
    CommaSeparated,
}
