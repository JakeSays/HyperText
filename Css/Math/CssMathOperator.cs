namespace HyperText.Css.Math;

// The operators and functions of a calculation.
internal enum CssMathOperator : byte
{
    Add,
    Subtract,
    Multiply,

    // The parser turns a division into a multiplication with an inverted value, unless it can
    // compute the result.
    Divide,
    Invert,

    Minimum,
    Maximum,
    Clamp,

    RoundNearest,
    RoundUp,
    RoundDown,
    RoundToZero,
    Modulo,
    Remainder,

    Sine,
    Cosine,
    Tangent,
    ArcSine,
    ArcCosine,
    ArcTangent,

    // The angle of a point, from its two coordinates
    PointAngle,

    Power,
    SquareRoot,
    Hypotenuse,
    Logarithm,
    Exponential,

    AbsoluteValue,
    Sign,

    // The place of a value between two others, from 0 to 1
    Progress,

    // A calculation with the size of the content
    CalculatedSize,
}
