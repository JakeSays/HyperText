using System;
using HyperText.Css;

namespace HyperText.Style.Animations;

// When an animation starts, how long it lasts, and how often it repeats. The rules are those of Web
// Animations.
internal sealed class AnimationTiming : IEquatable<AnimationTiming>
{
    // Two times with a smaller difference are equal. The unit is a second, or the length of a
    // timeline that depends on the scroll position.
    private const double Tolerance = 1e-6;

    // The seconds before the start. A negative number means that the animation starts in the
    // middle.
    public double Delay { get; }

    // The seconds for one repetition
    public double Duration { get; }

    // The time after the last repetition. There is only one if an animation cannot fill its
    // timeline, because it does not have any repetitions, for example.
    public double EndDelay { get; }

    // Whether the duration is the word "auto". The animation then fills a timeline that depends on
    // the scroll position. The clock does not have an end, so the duration is zero there.
    public bool HasAutoDuration { get; }

    // How often the animation runs, which can be infinite and does not have to be a whole number.
    public double IterationCount { get; }

    // One of the words of the property "animation-direction"
    public CssValueKeyword Direction { get; }

    // One of the words of the property "animation-fill-mode", which determines whether there is an
    // effect before the start and after the end.
    public CssValueKeyword FillMode { get; }

    public bool IsInfinite => double.IsPositiveInfinity(IterationCount);

    // The time from the creation of the animation to its end
    public double EndTime => double.Max(0, Delay + ActiveDuration + EndDelay);

    private double ActiveDuration => Duration == 0 || IterationCount == 0
        ? 0
        : Duration * IterationCount;

    // Between these times, the animation has an effect for each fill mode.
    private double ActiveStart => double.Max(double.Min(Delay, EndTime), 0);

    private double ActiveEnd => double.Max(double.Min(Delay + ActiveDuration, EndTime), 0);

    private bool FillsBackwards => FillMode is CssValueKeyword.Backwards or CssValueKeyword.Both;

    private bool FillsForwards => FillMode is CssValueKeyword.Forwards or CssValueKeyword.Both;

    public AnimationTiming(
        double delay,
        double duration,
        double iterationCount,
        CssValueKeyword direction,
        CssValueKeyword fillMode,
        bool hasAutoDuration = false,
        double endDelay = 0)
    {
        EndDelay = endDelay;
        Delay = delay;
        Duration = duration;
        IterationCount = iterationCount;
        Direction = direction;
        FillMode = fillMode;
        HasAutoDuration = hasAutoDuration;
    }

    // The time is the number of seconds since the animation was created. The delay is a part of it.
    // An animation that runs forward does not have an effect at its end anymore, and one that runs
    // backward does not have one at its start.
    public AnimationMoment FindMoment(double time, PhaseEdges excludedEdges = PhaseEdges.End)
    {
        var start = ActiveStart;
        if (Math.Abs(time - start) <= Tolerance)
        {
            time = start;
        }

        if (time < start || (time == start && excludedEdges.HasFlag(PhaseEdges.Start)))
        {
            double? firstProgress = FillsBackwards
                ? FindProgress(double.Max(time - Delay, 0), true)
                : null;
            return new AnimationMoment(firstProgress, true, start - time);
        }

        var end = ActiveEnd;
        if (Math.Abs(time - end) <= Tolerance)
        {
            time = end;
        }

        if (time > end || (time == end && excludedEdges.HasFlag(PhaseEdges.End)))
        {
            double? lastProgress = FillsForwards
                ? FindProgress(double.Clamp(time - Delay, 0, ActiveDuration), false)
                : null;
            return new AnimationMoment(lastProgress, false, null);
        }

        return new AnimationMoment(FindProgress(time - Delay, false), false, 0);
    }

    // How many seconds remain until the effect of an animation that runs backward can change again.
    // The result is null if it stays forever.
    public double? FindReversedWait(double time)
    {
        if (time > ActiveEnd)
        {
            return time - ActiveEnd;
        }

        return time > ActiveStart
            ? 0
            : null;
    }

    // The same timing for a timeline that depends on the scroll position. The unit is the length of
    // the whole timeline, and the animation fills the part of it that has the given length.
    public AnimationTiming CreateProportional(double length)
    {
        var end = EndTime;
        if (HasAutoDuration)
        {
            var share = IterationCount > 0
                ? length / IterationCount
                : 0;
            var rest = share == 0
                ? 1
                : 0;
            return new AnimationTiming(0, share, IterationCount, Direction, FillMode, endDelay: rest);
        }

        if (end == 0 || IterationCount == 0 || double.IsPositiveInfinity(end))
        {
            // Each of infinitely many repetitions gets nothing.
            return new AnimationTiming(0, 0, IterationCount, Direction, FillMode);
        }

        var scale = length / end;
        return new AnimationTiming(Delay * scale, Duration * scale, IterationCount, Direction, FillMode);
    }

    public bool Equals(AnimationTiming? other)
    {
        return other is not null
            && Delay == other.Delay
            && Duration == other.Duration
            && HasAutoDuration == other.HasAutoDuration
            && IterationCount == other.IterationCount
            && EndDelay == other.EndDelay
            && Direction == other.Direction
            && FillMode == other.FillMode;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as AnimationTiming);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Delay, Duration, EndDelay, HasAutoDuration, IterationCount, Direction, FillMode);
    }

    private double FindProgress(double activeTime, bool isBefore)
    {
        var emptyProgress = isBefore
            ? 0
            : IterationCount;
        var repetitions = Duration == 0
            ? emptyProgress
            : activeTime / Duration;
        var progress = double.IsPositiveInfinity(repetitions)
            ? 0
            : repetitions % 1;

        // At the very end, the last repetition is finished instead of another one that starts.
        var isAtEnd = !isBefore && IterationCount != 0 && Math.Abs(activeTime - ActiveDuration) <= Tolerance;
        if (isAtEnd && progress <= Tolerance)
        {
            progress = 1;
        }

        var iteration = Math.Floor(repetitions);
        if (progress == 1)
        {
            iteration = double.Max(iteration - 1, 0);
        }

        return IsReversed(iteration)
            ? 1 - progress
            : progress;
    }

    private bool IsReversed(double iteration)
    {
        // After infinitely many repetitions, the number counts as an even one.
        var isOdd = double.IsFinite(iteration) && iteration % 2 == 1;
        return Direction switch
        {
            CssValueKeyword.Normal => false,
            CssValueKeyword.Reverse => true,
            CssValueKeyword.Alternate => isOdd,
            CssValueKeyword.AlternateReverse => !isOdd,
            _ => throw new InvalidOperationException("The word does not describe a direction."),
        };
    }
}
