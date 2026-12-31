using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HyperText.Benchmarks;

// The time and the memory of several stages for a single message. Each stage can happen several
// times, and starts when the one before it ends.
internal sealed class StageClock
{
    private readonly Dictionary<string, List<double>> _times = [];
    private readonly Dictionary<string, List<double>> _sizes = [];
    private long _start;
    private long _startSize;

    // The stages in the order of their first end
    public List<string> Stages { get; } = [];

    public void Start()
    {
        _startSize = GC.GetAllocatedBytesForCurrentThread();
        _start = Stopwatch.GetTimestamp();
    }

    public void End(string stage)
    {
        const double BytesPerKilobyte = 1_000;
        var time = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
        var size = (GC.GetAllocatedBytesForCurrentThread() - _startSize) / BytesPerKilobyte;
        if (!_times.TryGetValue(stage, out var times))
        {
            times = [];
            _times.Add(stage, times);
            _sizes.Add(stage, []);
            Stages.Add(stage);
        }

        times.Add(time);
        _sizes[stage].Add(size);
        Start();
    }

    // The usual time of a stage in milliseconds. A single slow round does not have an influence.
    public double FindTime(string stage)
    {
        return FindMedian(_times[stage]);
    }

    // The memory that a stage usually allocates, in kilobytes
    public double FindSize(string stage)
    {
        return FindMedian(_sizes[stage]);
    }

    private static double FindMedian(List<double> values)
    {
        values.Sort();
        return values[values.Count / 2];
    }
}
