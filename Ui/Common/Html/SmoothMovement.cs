using System;
using HyperText.Layout.Geometry;

namespace HyperText.Ui.Common.Html;

// Moves the content of a box to another scroll position within a short time.
internal sealed class SmoothMovement
{
    // As in Chrome, a longer way needs more time, up to this limit.
    private const double LongestTime = 0.7;
    private const double SecondShare = 1.0 / 60;

    private readonly PhysicalOffset _start;
    private readonly double _duration;
    private readonly TimeProvider _clock;
    private readonly long _startTime;

    public PhysicalOffset End { get; }

    public bool IsFinished => FindShare() >= 1;

    public SmoothMovement(PhysicalOffset start, PhysicalOffset end, TimeProvider clock)
    {
        _clock = clock;
        _startTime = clock.GetTimestamp();
        _start = start;
        End = end;
        var distance = end - start;
        var length = Math.Max(Math.Abs(distance.Left.ToDouble()), Math.Abs(distance.Top.ToDouble()));
        _duration = Math.Min(LongestTime, Math.Sqrt(length) * SecondShare);
    }

    // The current position in whole pixels
    public PhysicalOffset FindPosition()
    {
        // The movement starts and ends slowly.
        const int SlowEnds = 3;
        const int FastMiddle = 2;
        var share = FindShare();
        if (share >= 1)
        {
            return End;
        }

        share = share * share * (SlowEnds - (FastMiddle * share));
        var distance = End - _start;
        return new PhysicalOffset(
            _start.Left + LayoutUnit.FromPixels(Math.Round(distance.Left.ToDouble() * share)),
            _start.Top + LayoutUnit.FromPixels(Math.Round(distance.Top.ToDouble() * share)));
    }

    private double FindShare()
    {
        return _duration > 0
            ? _clock.GetElapsedTime(_startTime).TotalSeconds / _duration
            : 1;
    }
}
