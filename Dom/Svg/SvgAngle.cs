using System;

namespace HyperText.Dom.Svg;

/// <summary>
/// An angle in an attribute of SVG, for example <c>45deg</c>. The default value is 0.
/// </summary>
public readonly struct SvgAngle : IEquatable<SvgAngle>
{
    private const double DegreesPerTurn = 360;
    private const double GradiansPerTurn = 400;

    /// <summary>The number in front of the unit.</summary>
    public double Number { get; }

    /// <summary>The unit.</summary>
    public AngleUnit Unit { get; }

    /// <summary>The angle in degrees.</summary>
    public double Degrees => Number * GetDegreeCount(Unit);

    /// <summary>Creates an angle.</summary>
    /// <param name="number">The number in front of the unit, which has to be finite.</param>
    /// <param name="unit">The unit.</param>
    public SvgAngle(double number, AngleUnit unit = AngleUnit.None)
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

    /// <summary>Checks whether two angles are equal.</summary>
    /// <param name="left">The first angle.</param>
    /// <param name="right">The second angle.</param>
    /// <returns>True if they have the same number and unit.</returns>
    public static bool operator ==(SvgAngle left, SvgAngle right)
    {
        return left.Equals(right);
    }

    /// <summary>Checks whether two angles are different.</summary>
    /// <param name="left">The first angle.</param>
    /// <param name="right">The second angle.</param>
    /// <returns>True if the number or the unit is different.</returns>
    public static bool operator !=(SvgAngle left, SvgAngle right)
    {
        return !left.Equals(right);
    }

    /// <summary>Reads an angle from its text.</summary>
    /// <param name="text">
    /// The text, such as <c>90</c> or <c>0.25turn</c>. White space around it does not matter.
    /// </param>
    /// <returns>The angle, or null if the text is something else.</returns>
    public static SvgAngle? Parse(string text)
    {
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        if (!reader.ReadNumber(out var number) || FindUnit(reader.ReadLetters()) is not { } unit)
        {
            return null;
        }

        reader.SkipSpaces();
        return reader.IsAtEnd
            ? new SvgAngle(number, unit)
            : null;
    }

    /// <summary>Calculates the same angle in another unit.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>The angle.</returns>
    public SvgAngle ConvertTo(AngleUnit unit)
    {
        // A result that is too large becomes the largest possible number.
        var number = Degrees / GetDegreeCount(unit);
        return new SvgAngle(double.Clamp(number, double.MinValue, double.MaxValue), unit);
    }

    /// <summary>Compares the number and the unit.</summary>
    /// <param name="other">The angle to compare with.</param>
    /// <returns>True if they are equal. The same angle in another unit is different.</returns>
    public bool Equals(SvgAngle other)
    {
        return Number.Equals(other.Number) && Unit == other.Unit;
    }

    /// <summary>Compares the number and the unit.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal angle.</returns>
    public override bool Equals(object? other)
    {
        return other is SvgAngle angle && Equals(angle);
    }

    /// <summary>Computes a hash code from the number and the unit.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Number, Unit);
    }

    /// <summary>Returns the form of the angle in markup.</summary>
    /// <returns>The number with its unit, for example <c>45deg</c>.</returns>
    public override string ToString()
    {
        return $"{NumberRules.Format(Number)}{GetUnitText(Unit)}";
    }

    private static AngleUnit? FindUnit(ReadOnlySpan<char> text)
    {
        foreach (var unit in Enum.GetValues<AngleUnit>())
        {
            if (text.Equals(GetUnitText(unit), StringComparison.OrdinalIgnoreCase))
            {
                return unit;
            }
        }

        return null;
    }

    private static string GetUnitText(AngleUnit unit)
    {
        return unit switch
        {
            AngleUnit.None => "",
            AngleUnit.Degree => "deg",
            AngleUnit.Radian => "rad",
            AngleUnit.Gradian => "grad",
            AngleUnit.Turn => "turn",
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined."),
        };
    }

    private static double GetDegreeCount(AngleUnit unit)
    {
        return unit switch
        {
            AngleUnit.None or AngleUnit.Degree => 1,
            AngleUnit.Radian => DegreesPerTurn / Math.Tau,
            AngleUnit.Gradian => DegreesPerTurn / GradiansPerTurn,
            AngleUnit.Turn => DegreesPerTurn,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined."),
        };
    }
}
