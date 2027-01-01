using System;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Input;

// Counts the clicks at the same place for toolkits that only report double clicks. The third click
// selects a whole paragraph.
internal sealed class ClickCounter
{
    private readonly TimeSpan _maximumPause;
    private readonly double _maximumDistance;
    private ViewPoint _lastPosition;
    private TimeSpan _lastTime;
    private PointerButtons _lastButton;
    private int _count;

    // The pause and the distance are settings of the operating system.
    public ClickCounter(TimeSpan maximumPause, double maximumDistance)
    {
        _maximumPause = maximumPause;
        _maximumDistance = maximumDistance;
    }

    // Returns the number of this click. The time can start anywhere, but must not go back.
    public int Count(ViewPoint position, PointerButtons button, TimeSpan time)
    {
        var distance = position - _lastPosition;
        var continues = _count > 0
            && button == _lastButton
            && time - _lastTime <= _maximumPause
            && Math.Abs(distance.X) <= _maximumDistance
            && Math.Abs(distance.Y) <= _maximumDistance;
        _count = continues
            ? _count + 1
            : 1;
        _lastPosition = position;
        _lastButton = button;
        _lastTime = time;
        return _count;
    }
}
