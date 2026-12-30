using System;

namespace HyperText.Painting.Fonts.Web;

// The weights, widths or slants that a font supports. Most fonts only have a single one.
internal readonly struct FontRange : IEquatable<FontRange>
{
    public float Minimum { get; }

    public float Maximum { get; }

    // Whether the style sheet does not define the range, so that a variable font can use everything that it supports.
    public bool IsAutomatic { get; }

    public FontRange(float value, bool isAutomatic)
    {
        Minimum = value;
        Maximum = value;
        IsAutomatic = isAutomatic;
    }

    // The two ends can have any order.
    public FontRange(float first, float second)
    {
        Minimum = Math.Min(first, second);
        Maximum = Math.Max(first, second);
    }

    public bool Includes(float value)
    {
        return value >= Minimum && value <= Maximum;
    }

    public float Clamp(float value)
    {
        return Math.Clamp(value, Minimum, Maximum);
    }

    public FontRange Unite(FontRange other)
    {
        return new FontRange(Math.Min(Minimum, other.Minimum), Math.Max(Maximum, other.Maximum));
    }

    public bool Equals(FontRange other)
    {
        return Minimum == other.Minimum && Maximum == other.Maximum && IsAutomatic == other.IsAutomatic;
    }

    public override bool Equals(object? obj)
    {
        return obj is FontRange other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Minimum, Maximum, IsAutomatic);
    }
}
