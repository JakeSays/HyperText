namespace HyperText.Css.Math;

// Where a calculation contains a keyword.
internal enum CssMathKeywordKind : byte
{
    // The size of the content in "calc-size()", such as "auto", or "size" as the name for the
    // result of the first argument.
    Size,

    // A channel of the original color in a relative color, such as "r".
    ColorChannel,

    // The word "none" as a limit of "clamp()".
    NoLimit,
}
