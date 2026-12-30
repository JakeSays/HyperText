namespace HyperText.Css.Values;

// What a registered custom property or the function "attr()" can contain.
internal enum CssSyntaxType : byte
{
    // A certain word.
    Word,

    Angle,
    Color,
    CustomIdentifier,
    Image,
    Integer,
    Length,
    LengthPercentage,
    Number,
    Percentage,
    Resolution,
    String,
    Time,
    TransformFunction,
    TransformList,
    Url,
}
