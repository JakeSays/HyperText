namespace HyperText.Css.Math;

// The type of the result of a calculation.
internal enum CssMathCategory : byte
{
    Number,
    Length,
    Percentage,

    // Only the layout can compute the result, because it depends on a percentage of a length, on an
    // anchor or on the content.
    LengthPercentage,
    Angle,

    // An angle that depends on a percentage of another angle. This is only possible in some
    // gradients.
    AnglePercentage,
    Time,
    Frequency,
    Resolution,

    // The square of a length and similar results. They are only valid as a part of a larger
    // calculation.
    Intermediate,
    Identifier,
    Other,
}
