namespace HyperText.Css.Values;

// Which numbers are valid. The result of a calculation is rounded or limited later instead.
internal enum CssNumberRange : byte
{
    All,
    NonNegative,
    Integer,
    NonNegativeInteger,
    PositiveInteger,
}
