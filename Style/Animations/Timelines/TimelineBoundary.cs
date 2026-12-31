using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations.Timelines;

// A place such as "entry 25%", at which an animation starts or ends
internal readonly struct TimelineBoundary : IEquatable<TimelineBoundary>
{
    // The part of the way, such as "cover" or "entry", or null for all of it
    public CssValueKeyword? RangeName { get; }

    // The distance from the start of this part. A percentage relates to its length.
    public StyleLength Offset { get; }

    public TimelineBoundary(CssValueKeyword? rangeName, StyleLength offset)
    {
        RangeName = rangeName;
        Offset = offset;
    }

    // Reads an item of a property such as "animation-range-start". The percentage is that of a name
    // that stands alone. The result is null for the words "normal" and "auto".
    public static TimelineBoundary? Create(CssValue? value, float usualPercentage)
    {
        switch (value)
        {
            case null:
            case CssKeywordValue { Keyword: CssValueKeyword.Normal or CssValueKeyword.Auto }:
                return null;
            case CssKeywordValue name:
                return new TimelineBoundary(name.Keyword, StyleLength.CreatePercentage(usualPercentage));
            case CssListValue { Values: [CssKeywordValue name, var offset] }:
                return new TimelineBoundary(name.Keyword, StyleLength.Create(offset));
            case CssListValue { Values: [var offset] }:
                return new TimelineBoundary(null, StyleLength.Create(offset));
            default:
                return new TimelineBoundary(null, StyleLength.Create(value));
        }
    }

    public bool Equals(TimelineBoundary other)
    {
        return RangeName == other.RangeName && Offset == other.Offset;
    }

    public override bool Equals(object? obj)
    {
        return obj is TimelineBoundary other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(RangeName, Offset);
    }

    public static bool operator ==(TimelineBoundary left, TimelineBoundary right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TimelineBoundary left, TimelineBoundary right)
    {
        return !left.Equals(right);
    }
}
