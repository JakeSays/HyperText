using System;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Layout.Styles;

// The value of a property such as "align-self" or "justify-content": a position, and a rule for
// boxes that are too large.
internal readonly struct BoxAlignment : IEquatable<BoxAlignment>
{
    // The word for the position, such as "center" or "space-between". For the last baseline, this
    // is "last".
    public CssValueKeyword Position { get; }

    // The word "safe" or "unsafe", or null if the value contains neither.
    public CssValueKeyword? Overflow { get; }

    // Whether the layout decides on the position.
    public bool IsNormal => Position is CssValueKeyword.Normal or CssValueKeyword.Auto or CssValueKeyword.Legacy;

    public BoxAlignment(CssValueKeyword position, CssValueKeyword? overflow = null)
    {
        Position = position;
        Overflow = overflow;
    }

    public static BoxAlignment Create(CssValue value)
    {
        switch (value)
        {
            case CssKeywordValue keyword:
                return new BoxAlignment(keyword.Keyword);
            case CssPairValue { First: CssKeywordValue first, Second: CssKeywordValue second }:
                return first.Keyword switch
                {
                    CssValueKeyword.Safe or CssValueKeyword.Unsafe => new BoxAlignment(second.Keyword, first.Keyword),
                    CssValueKeyword.Last => new BoxAlignment(CssValueKeyword.Last),
                    CssValueKeyword.Legacy => new BoxAlignment(second.Keyword),
                    _ => throw new ArgumentException("The first word is not defined.", nameof(value)),
                };
            default:
                throw new ArgumentException("The value is not an alignment.", nameof(value));
        }
    }

    public bool Equals(BoxAlignment other)
    {
        return Position == other.Position && Overflow == other.Overflow;
    }

    public override bool Equals(object? obj)
    {
        return obj is BoxAlignment other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Position, Overflow);
    }

    public static bool operator ==(BoxAlignment left, BoxAlignment right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(BoxAlignment left, BoxAlignment right)
    {
        return !left.Equals(right);
    }
}
