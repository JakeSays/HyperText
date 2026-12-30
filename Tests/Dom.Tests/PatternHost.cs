using System;

namespace HyperText.Dom.Tests;

// A host with its own limits for the patterns of form fields.
internal sealed class PatternHost : DocumentHost
{
    protected internal override int MaximumPatternDepth { get; }

    protected internal override TimeSpan MaximumPatternTime { get; }

    public PatternHost(int maximumPatternDepth, TimeSpan maximumPatternTime)
    {
        MaximumPatternDepth = maximumPatternDepth;
        MaximumPatternTime = maximumPatternTime;
    }
}
