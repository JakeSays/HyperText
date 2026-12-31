using System;

namespace HyperText.Dom.Forms;

/// <summary>
/// What is wrong with the value of a form field. Browsers call this object "ValidityState".
/// </summary>
[Flags]
public enum ValidityProblems
{
    /// <summary>The value is valid.</summary>
    None = 0,

    /// <summary>The field is required but empty.</summary>
    ValueMissing = 1,

    /// <summary>The value is not a mail address or not a URI.</summary>
    TypeMismatch = 2,

    /// <summary>The value does not match the <c>pattern</c> attribute.</summary>
    PatternMismatch = 4,

    /// <summary>
    /// The user typed more characters than the <c>maxlength</c> attribute allows.
    /// </summary>
    TooLong = 8,

    /// <summary>
    /// The user typed fewer characters than the <c>minlength</c> attribute requires.
    /// </summary>
    TooShort = 16,

    /// <summary>The value is less than the <c>min</c> attribute.</summary>
    RangeUnderflow = 32,

    /// <summary>The value is greater than the <c>max</c> attribute.</summary>
    RangeOverflow = 64,

    /// <summary>The value is between the steps that the <c>step</c> attribute allows.</summary>
    StepMismatch = 128,

    /// <summary>
    /// The user typed something that is not a value of this type, such as a word in a field for
    /// numbers.
    /// </summary>
    BadInput = 256,

    /// <summary>Code declared the value to be wrong.</summary>
    CustomError = 512,
}
