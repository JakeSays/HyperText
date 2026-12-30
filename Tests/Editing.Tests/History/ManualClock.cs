using System;

namespace HyperText.Editing.Tests.History;

// A clock that only moves with "Advance".
internal sealed class ManualClock : TimeProvider
{
    private long _timestamp;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return _timestamp;
    }

    public void Advance(double seconds)
    {
        _timestamp += TimeSpan.FromSeconds(seconds).Ticks;
    }
}
