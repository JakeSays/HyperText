using System;
using System.Text;

namespace HyperText.Css.Colors;

// How the colors between two others are calculated, such as "in hsl longer hue".
internal readonly struct CssColorInterpolation : IEquatable<CssColorInterpolation>
{
    public static readonly CssColorInterpolation Default = new(CssColorSpace.Oklab, CssHueInterpolation.Shorter);

    public CssColorSpace Space { get; }

    public CssHueInterpolation Hue { get; }

    public CssColorInterpolation(CssColorSpace space, CssHueInterpolation hue)
    {
        Space = space;
        Hue = hue;
    }

    public bool Equals(CssColorInterpolation other)
    {
        return Space == other.Space && Hue == other.Hue;
    }

    public override bool Equals(object? obj)
    {
        return obj is CssColorInterpolation other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Space, Hue);
    }

    public void AppendTo(StringBuilder output)
    {
        output.Append("in ").Append(CssColorSpaces.GetName(Space));
        var text = Hue switch
        {
            CssHueInterpolation.Shorter => "",
            CssHueInterpolation.Longer => " longer hue",
            CssHueInterpolation.Increasing => " increasing hue",
            CssHueInterpolation.Decreasing => " decreasing hue",
            _ => throw new InvalidOperationException("The direction is not defined."),
        };
        output.Append(text);
    }

    public static bool operator ==(CssColorInterpolation left, CssColorInterpolation right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CssColorInterpolation left, CssColorInterpolation right)
    {
        return !left.Equals(right);
    }
}
