using System;
using HyperText.Css;
using HyperText.Style.Values;

namespace HyperText.Style.Animations.Timelines;

// A scroll container, or an element on its way through one. The layout finds out about the current
// position.
internal readonly struct ScrollTimeline : IEquatable<ScrollTimeline>
{
    public static readonly ScrollTimeline Missing = new(TimelineKind.Missing, default);
    public static readonly ScrollTimeline Unresolved = new(TimelineKind.Unresolved, default);

    public TimelineKind Kind { get; }

    // The element that scrolls or moves, or the one whose container scrolls
    public StyleTarget Target { get; }

    // One of the words "block", "inline", "x" and "y"
    public CssValueKeyword Axis { get; }

    // The distances from the edges of the visible part at which the way of an element starts and
    // ends. The word "auto" stands for the property "scroll-padding".
    public StyleLength InsetStart { get; }

    public StyleLength InsetEnd { get; }

    public ScrollTimeline(TimelineKind kind, StyleTarget target, CssValueKeyword axis = CssValueKeyword.Block)
        : this(kind, target, axis, StyleLength.Auto, StyleLength.Auto)
    {
    }

    public ScrollTimeline(TimelineKind kind, StyleTarget target, CssValueKeyword axis, StyleLength insetStart, StyleLength insetEnd)
    {
        Kind = kind;
        Target = target;
        Axis = axis;
        InsetStart = insetStart;
        InsetEnd = insetEnd;
    }

    public bool Equals(ScrollTimeline other)
    {
        return Kind == other.Kind
            && Target == other.Target
            && Axis == other.Axis
            && InsetStart == other.InsetStart
            && InsetEnd == other.InsetEnd;
    }

    public override bool Equals(object? obj)
    {
        return obj is ScrollTimeline other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Target, Axis, InsetStart, InsetEnd);
    }

    public static bool operator ==(ScrollTimeline left, ScrollTimeline right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ScrollTimeline left, ScrollTimeline right)
    {
        return !left.Equals(right);
    }
}
