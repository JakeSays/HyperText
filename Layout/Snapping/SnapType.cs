using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Snapping;

// The meaning of the property "scroll-snap-type"
internal readonly struct SnapType : IEquatable<SnapType>
{
    // The directions in which the content stops at areas
    public bool IncludesHorizontal { get; }

    public bool IncludesVertical { get; }

    // Whether the content always stops at the same area in both directions.
    public bool IsPair { get; }

    // Whether the content never stops anywhere else.
    public bool IsMandatory { get; }

    public bool IsNone => !IncludesHorizontal && !IncludesVertical;

    private SnapType(bool includesHorizontal, bool includesVertical, bool isPair, bool isMandatory)
    {
        IncludesHorizontal = includesHorizontal;
        IncludesVertical = includesVertical;
        IsPair = isPair;
        IsMandatory = isMandatory;
    }

    public static SnapType Create(ComputedStyle style)
    {
        var value = style.Scroll.ScrollSnapType;
        var isMandatory = false;
        if (value is CssListValue list)
        {
            isMandatory = list.Values[1] is CssKeywordValue { Keyword: CssValueKeyword.Mandatory };
            value = list.Values[0];
        }

        var hasHorizontalLines = style.Direction.IsHorizontal;
        return ((CssKeywordValue)value).Keyword switch
        {
            CssValueKeyword.None or CssValueKeyword.Initial => default,
            CssValueKeyword.X => new SnapType(true, false, false, isMandatory),
            CssValueKeyword.Y => new SnapType(false, true, false, isMandatory),
            CssValueKeyword.Inline => new SnapType(hasHorizontalLines, !hasHorizontalLines, false, isMandatory),
            CssValueKeyword.Block => new SnapType(!hasHorizontalLines, hasHorizontalLines, false, isMandatory),
            CssValueKeyword.Both => new SnapType(true, true, false, isMandatory),
            CssValueKeyword.Pair => new SnapType(true, true, true, isMandatory),
            _ => throw new InvalidOperationException($"The snap type {value} is not defined."),
        };
    }

    public bool Includes(bool isHorizontal)
    {
        return isHorizontal
            ? IncludesHorizontal
            : IncludesVertical;
    }

    public bool Equals(SnapType other)
    {
        return IncludesHorizontal == other.IncludesHorizontal
            && IncludesVertical == other.IncludesVertical
            && IsPair == other.IsPair
            && IsMandatory == other.IsMandatory;
    }

    public override bool Equals(object? obj)
    {
        return obj is SnapType other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(IncludesHorizontal, IncludesVertical, IsPair, IsMandatory);
    }
}
