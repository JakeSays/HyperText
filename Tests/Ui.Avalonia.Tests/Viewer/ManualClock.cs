using System;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// A clock that stands still until the test moves it.
internal sealed class ManualClock : TimeProvider
{
    private long _time;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return _time;
    }

    public void Advance(TimeSpan duration)
    {
        _time += duration.Ticks;
    }
}
