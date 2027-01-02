using System;
using System.Globalization;

namespace HyperText.Layout.Geometry;

// A length in 1/64 of a pixel. Comparisons are exact, and arithmetic stops at the limits, so absurd
// sizes in a document cannot cause an overflow. The rounding of each operation is that of Chromium,
// because the same boxes need the same sizes.
internal readonly struct LayoutUnit : IEquatable<LayoutUnit>, IComparable<LayoutUnit>
{
    public const int PartsPerPixel = 64;

    private const int FractionBits = 6;

    public static readonly LayoutUnit Zero = new();
    public static readonly LayoutUnit Maximum = new(int.MaxValue);
    public static readonly LayoutUnit Minimum = new(int.MinValue);

    // A little less than the maximum, so that a result with a rounding error stays below it.
    public static readonly LayoutUnit NearlyMaximum = new(int.MaxValue - (PartsPerPixel / 2));

    // Stands for a size that is not known yet.
    public static readonly LayoutUnit Indefinite = new(-PartsPerPixel);

    // The number of parts
    public int RawValue { get; }

    public bool IsIndefinite => RawValue == -PartsPerPixel;

    public bool IsZero => RawValue == 0;

    // Whether the length is a whole number of pixels.
    public bool IsInteger => RawValue % PartsPerPixel == 0;

    private LayoutUnit(int rawValue)
    {
        RawValue = rawValue;
    }

    public static LayoutUnit FromRawValue(int rawValue)
    {
        return new LayoutUnit(rawValue);
    }

    public static LayoutUnit FromRawValue(long rawValue)
    {
        return new LayoutUnit(int.CreateSaturating(rawValue));
    }

    public static LayoutUnit FromPixels(int pixels)
    {
        return FromRawValue((long)pixels * PartsPerPixel);
    }

    // Leaves out what is smaller than a part.
    public static LayoutUnit FromPixels(float pixels)
    {
        return new LayoutUnit(int.CreateSaturating(pixels * PartsPerPixel));
    }

    public static LayoutUnit FromPixels(double pixels)
    {
        return new LayoutUnit(int.CreateSaturating(pixels * PartsPerPixel));
    }

    public static LayoutUnit Ceiling(float pixels)
    {
        return new LayoutUnit(int.CreateSaturating(MathF.Ceiling(pixels * PartsPerPixel)));
    }

    public static LayoutUnit Floor(float pixels)
    {
        return new LayoutUnit(int.CreateSaturating(MathF.Floor(pixels * PartsPerPixel)));
    }

    public static LayoutUnit Round(float pixels)
    {
        return new LayoutUnit(int.CreateSaturating(MathF.Round(pixels * PartsPerPixel, MidpointRounding.AwayFromZero)));
    }

    public static LayoutUnit Max(LayoutUnit first, LayoutUnit second)
    {
        return first.RawValue >= second.RawValue
            ? first
            : second;
    }

    public static LayoutUnit Min(LayoutUnit first, LayoutUnit second)
    {
        return first.RawValue <= second.RawValue
            ? first
            : second;
    }

    // The whole number that results from moving a box to the device pixels: its size there depends
    // on its position. A box never disappears, unless it is thinner than 1/16 of a pixel.
    public static int SnapSize(LayoutUnit size, LayoutUnit location)
    {
        const int SmallestVisibleSize = 4;
        var fraction = location.Fraction;
        var result = (fraction + size).ToNearestInteger() - fraction.ToNearestInteger();
        if (result == 0 && (size.RawValue > SmallestVisibleSize || size.RawValue < -SmallestVisibleSize))
        {
            return size.RawValue > 0
                ? 1
                : -1;
        }

        return result;
    }

    // Has the sign of the number.
    public LayoutUnit Fraction => new(RawValue % PartsPerPixel);

    public int ToInteger()
    {
        return RawValue / PartsPerPixel;
    }

    public int ToNearestInteger()
    {
        return ToInteger() + ((Fraction.RawValue + (PartsPerPixel / 2)) >> FractionBits);
    }

    public int ToCeiling()
    {
        return RawValue >= 0
            ? (int)(((long)RawValue + PartsPerPixel - 1) / PartsPerPixel)
            : ToInteger();
    }

    public int ToFloor()
    {
        return RawValue >> FractionBits;
    }

    public float ToSingle()
    {
        return (float)RawValue / PartsPerPixel;
    }

    public double ToDouble()
    {
        return (double)RawValue / PartsPerPixel;
    }

    public LayoutUnit ToAbsolute()
    {
        return RawValue < 0
            ? -this
            : this;
    }

    public LayoutUnit ClampNegativeToZero()
    {
        return RawValue < 0
            ? Zero
            : this;
    }

    public LayoutUnit ClampPositiveToZero()
    {
        return RawValue > 0
            ? Zero
            : this;
    }

    public LayoutUnit ClampIndefiniteToZero()
    {
        return IsIndefinite
            ? Zero
            : this;
    }

    // The next larger number
    public LayoutUnit AddPart()
    {
        return RawValue < int.MaxValue
            ? new LayoutUnit(RawValue + 1)
            : this;
    }

    // Multiplies and divides with full precision between the two steps.
    public LayoutUnit Scale(LayoutUnit numerator, LayoutUnit denominator)
    {
        return FromRawValue((long)RawValue * numerator.RawValue / denominator.RawValue);
    }

    public LayoutUnit Scale(float factor)
    {
        return FromPixels(ToSingle() * factor);
    }

    public bool Equals(LayoutUnit other)
    {
        return RawValue == other.RawValue;
    }

    public override bool Equals(object? obj)
    {
        return obj is LayoutUnit other && Equals(other);
    }

    public override int GetHashCode()
    {
        return RawValue;
    }

    public int CompareTo(LayoutUnit other)
    {
        return RawValue.CompareTo(other.RawValue);
    }

    public override string ToString()
    {
        return ToDouble().ToString(CultureInfo.InvariantCulture);
    }

    public static LayoutUnit operator +(LayoutUnit left, LayoutUnit right)
    {
        return FromRawValue((long)left.RawValue + right.RawValue);
    }

    public static LayoutUnit operator -(LayoutUnit left, LayoutUnit right)
    {
        return FromRawValue((long)left.RawValue - right.RawValue);
    }

    public static LayoutUnit operator -(LayoutUnit value)
    {
        return FromRawValue(-(long)value.RawValue);
    }

    public static LayoutUnit operator *(LayoutUnit left, LayoutUnit right)
    {
        return FromRawValue((long)left.RawValue * right.RawValue / PartsPerPixel);
    }

    public static LayoutUnit operator *(LayoutUnit left, int right)
    {
        return FromRawValue((long)left.RawValue * right);
    }

    public static LayoutUnit operator /(LayoutUnit left, LayoutUnit right)
    {
        return FromRawValue((long)left.RawValue * PartsPerPixel / right.RawValue);
    }

    public static LayoutUnit operator /(LayoutUnit left, int right)
    {
        return new LayoutUnit(left.RawValue / right);
    }

    public static bool operator ==(LayoutUnit left, LayoutUnit right)
    {
        return left.RawValue == right.RawValue;
    }

    public static bool operator !=(LayoutUnit left, LayoutUnit right)
    {
        return left.RawValue != right.RawValue;
    }

    public static bool operator <(LayoutUnit left, LayoutUnit right)
    {
        return left.RawValue < right.RawValue;
    }

    public static bool operator >(LayoutUnit left, LayoutUnit right)
    {
        return left.RawValue > right.RawValue;
    }

    public static bool operator <=(LayoutUnit left, LayoutUnit right)
    {
        return left.RawValue <= right.RawValue;
    }

    public static bool operator >=(LayoutUnit left, LayoutUnit right)
    {
        return left.RawValue >= right.RawValue;
    }
}
