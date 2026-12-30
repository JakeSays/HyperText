namespace HyperText.Style.Values;

internal enum StyleLengthKind : byte
{
    // A word such as "auto" or "min-content"
    Keyword,

    Pixels,
    Percentage,

    // Pixels plus a percentage, such as "calc(100% - 20px)"
    Sum,

    // Any other calculation, such as "min(50%, 400px)"
    Calculation,

    // A number that lacks a unit, such as a line height that is a multiple of the font size
    Number,
}
