using System;

namespace HyperText.Dom.Svg;

/// <summary>
/// A length in an attribute of SVG, for example <c>50%</c>. The default value is 0.
/// </summary>
public readonly struct SvgLength : IEquatable<SvgLength>
{
    /// <summary>The number in front of the unit.</summary>
    public double Number { get; }

    /// <summary>The unit.</summary>
    public LengthUnit Unit { get; }

    /// <summary>
    /// The length in pixels, or null if it depends on the font or on the size of something else.
    /// </summary>
    public double? Pixels => Number * LengthUnits.GetPixelCount(Unit);

    /// <summary>Creates a length.</summary>
    /// <param name="number">The number in front of the unit, which has to be finite.</param>
    /// <param name="unit">The unit.</param>
    public SvgLength(double number, LengthUnit unit = LengthUnit.None)
    {
        if (!double.IsFinite(number))
        {
            throw new ArgumentOutOfRangeException(nameof(number), number, "The number must be finite.");
        }

        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined.");
        }

        Number = number;
        Unit = unit;
    }

    /// <summary>Creates a length in pixels, which SVG expresses as a number alone.</summary>
    /// <param name="number">The number of pixels.</param>
    public static implicit operator SvgLength(double number)
    {
        return new SvgLength(number);
    }

    /// <summary>Checks whether two lengths are equal.</summary>
    /// <param name="left">The first length.</param>
    /// <param name="right">The second length.</param>
    /// <returns>True if they have the same number and unit.</returns>
    public static bool operator ==(SvgLength left, SvgLength right)
    {
        return left.Equals(right);
    }

    /// <summary>Checks whether two lengths are different.</summary>
    /// <param name="left">The first length.</param>
    /// <param name="right">The second length.</param>
    /// <returns>True if the number or the unit is different.</returns>
    public static bool operator !=(SvgLength left, SvgLength right)
    {
        return !left.Equals(right);
    }

    /// <summary>Reads a length from its text.</summary>
    /// <param name="text">
    /// The text, such as <c>50%</c> or <c>1.5cm</c>. White space around it does not matter.
    /// </param>
    /// <returns>The length, or null if the text is something else.</returns>
    public static SvgLength? Parse(string text)
    {
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        if (!Read(ref reader, out var length))
        {
            return null;
        }

        reader.SkipSpaces();
        return reader.IsAtEnd
            ? length
            : null;
    }

    /// <summary>Calculates the same length in another unit.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>
    /// The length, or null if any of the two units depends on the font or on the size of something
    /// else.
    /// </returns>
    public SvgLength? ConvertTo(LengthUnit unit)
    {
        if (unit == Unit)
        {
            return this;
        }

        return Pixels / LengthUnits.GetPixelCount(unit) is { } number && double.IsFinite(number)
            ? new SvgLength(number, unit)
            : null;
    }

    /// <summary>Compares the number and the unit.</summary>
    /// <param name="other">The length to compare with.</param>
    /// <returns>True if they are equal. The same length in another unit is different.</returns>
    public bool Equals(SvgLength other)
    {
        return Number.Equals(other.Number) && Unit == other.Unit;
    }

    /// <summary>Compares the number and the unit.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal length.</returns>
    public override bool Equals(object? other)
    {
        return other is SvgLength length && Equals(length);
    }

    /// <summary>Computes a hash code from the number and the unit.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Number, Unit);
    }

    /// <summary>Returns the form of the length in markup.</summary>
    /// <returns>The number with its unit, for example <c>50%</c>.</returns>
    public override string ToString()
    {
        return $"{NumberRules.Format(Number)}{LengthUnits.GetText(Unit)}";
    }

    // The unit has to follow the number immediately.
    internal static bool Read(ref SvgReader reader, out SvgLength length)
    {
        length = default;
        if (!reader.ReadNumber(out var number))
        {
            return false;
        }

        if (reader.SkipCharacter('%'))
        {
            length = new SvgLength(number, LengthUnit.Percentage);
            return true;
        }

        if (LengthUnits.Find(reader.ReadLetters()) is not { } unit)
        {
            return false;
        }

        length = new SvgLength(number, unit);
        return true;
    }
}
