using System;

namespace HyperText.Style.Animations.Timelines;

// The part of a timeline that an animation belongs to
internal readonly struct AnimationRange : IEquatable<AnimationRange>
{
    private const float FullPercentage = 100;

    // The start and the end, or null for those of the timeline
    public TimelineBoundary? Start { get; }

    public TimelineBoundary? End { get; }

    public AnimationRange(TimelineBoundary? start, TimelineBoundary? end)
    {
        Start = start;
        End = end;
    }

    public static AnimationRange Create(MotionStyleGroup motion, int index)
    {
        return new AnimationRange(
            TimelineBoundary.Create(MotionValues.FindItem(motion.AnimationRangeStart, index), 0),
            TimelineBoundary.Create(MotionValues.FindItem(motion.AnimationRangeEnd, index), FullPercentage));
    }

    // The part of the timeline that is finished at the start of the animation
    public double FindStart(TimelineState state)
    {
        return Start is { } start
            ? state.FindProgress(start)
            : 0;
    }

    public double FindEnd(TimelineState state)
    {
        return End is { } end
            ? state.FindProgress(end)
            : 1;
    }

    public bool Equals(AnimationRange other)
    {
        return Start == other.Start && End == other.End;
    }

    public override bool Equals(object? obj)
    {
        return obj is AnimationRange other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Start, End);
    }

    public static bool operator ==(AnimationRange left, AnimationRange right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(AnimationRange left, AnimationRange right)
    {
        return !left.Equals(right);
    }
}
