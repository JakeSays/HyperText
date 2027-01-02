using System;
using System.Collections.Generic;

namespace HyperText.Dom.Svg;

/// <summary>
/// The value of a <c>preserveAspectRatio</c> attribute, for example <c>xMinYMin slice</c>. The
/// default value places the whole image in the middle.
/// </summary>
public readonly struct SvgAspectRatio : IEquatable<SvgAspectRatio>
{
    private const string ContainKeyword = "meet";
    private const string CoverKeyword = "slice";

    private static readonly Dictionary<string, SvgAlignment> Alignments = new(StringComparer.Ordinal)
    {
        ["none"] = SvgAlignment.None,
        ["xMinYMin"] = SvgAlignment.TopLeft,
        ["xMidYMin"] = SvgAlignment.Top,
        ["xMaxYMin"] = SvgAlignment.TopRight,
        ["xMinYMid"] = SvgAlignment.Left,
        ["xMidYMid"] = SvgAlignment.Center,
        ["xMaxYMid"] = SvgAlignment.Right,
        ["xMinYMax"] = SvgAlignment.BottomLeft,
        ["xMidYMax"] = SvgAlignment.Bottom,
        ["xMaxYMax"] = SvgAlignment.BottomRight,
    };

    /// <summary>Where the image is placed.</summary>
    public SvgAlignment Alignment { get; }

    /// <summary>How large the image is.</summary>
    public SvgScaling Scaling { get; }

    /// <summary>Creates a value.</summary>
    /// <param name="alignment">Where the image is placed.</param>
    /// <param name="scaling">How large the image is.</param>
    public SvgAspectRatio(SvgAlignment alignment, SvgScaling scaling = SvgScaling.Contain)
    {
        if (!Enum.IsDefined(alignment))
        {
            throw new ArgumentOutOfRangeException(nameof(alignment), alignment, "The alignment is not defined.");
        }

        if (!Enum.IsDefined(scaling))
        {
            throw new ArgumentOutOfRangeException(nameof(scaling), scaling, "The scaling is not defined.");
        }

        Alignment = alignment;
        Scaling = scaling;
    }

    /// <summary>Checks whether two values are equal.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>True if they have the same place and size.</returns>
    public static bool operator ==(SvgAspectRatio left, SvgAspectRatio right)
    {
        return left.Equals(right);
    }

    /// <summary>Checks whether two values are different.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>True if the place or the size is different.</returns>
    public static bool operator !=(SvgAspectRatio left, SvgAspectRatio right)
    {
        return !left.Equals(right);
    }

    /// <summary>Reads a value from its text.</summary>
    /// <param name="text">
    /// The text, such as <c>xMinYMin slice</c>. Uppercase and lowercase letters are different.
    /// </param>
    /// <returns>The value, or null if the text is something else.</returns>
    public static SvgAspectRatio? Parse(string text)
    {
        var words = AsciiWhiteSpace.Collapse(text).Split(' ');
        if (words.Length > 2 || !Alignments.TryGetValue(words[0], out var alignment))
        {
            return null;
        }

        return words switch
        {
            [_] or [_, ContainKeyword] => new SvgAspectRatio(alignment),
            [_, CoverKeyword] => new SvgAspectRatio(alignment, SvgScaling.Cover),
            _ => null,
        };
    }

    /// <summary>Compares the place and the size.</summary>
    /// <param name="other">The value to compare with.</param>
    /// <returns>True if they are equal.</returns>
    public bool Equals(SvgAspectRatio other)
    {
        return Alignment == other.Alignment && Scaling == other.Scaling;
    }

    /// <summary>Compares the place and the size.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal value.</returns>
    public override bool Equals(object? other)
    {
        return other is SvgAspectRatio ratio && Equals(ratio);
    }

    /// <summary>Computes a hash code from the place and the size.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Alignment, Scaling);
    }

    /// <summary>Returns the form of the value in markup.</summary>
    /// <returns>The text, for example <c>xMinYMin slice</c>.</returns>
    public override string ToString()
    {
        var text = "";
        foreach (var (keyword, alignment) in Alignments)
        {
            if (alignment == Alignment)
            {
                text = keyword;
            }
        }

        return Scaling is SvgScaling.Cover
            ? $"{text} {CoverKeyword}"
            : text;
    }
}
