using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HyperText.Benchmarks;

/// <summary>
/// The time and the memory of several stages for a single input. Each stage can happen several
/// times, and starts when the one before it ends.
/// </summary>
public sealed class StageClock
{
    private readonly Dictionary<string, List<double>> _times = [];
    private readonly Dictionary<string, List<double>> _sizes = [];
    private long _start;
    private long _startSize;

    /// <summary>The stages in the order of their first end.</summary>
    public List<string> Stages { get; } = [];

    /// <summary>Starts the first stage. What happened before does not count.</summary>
    public void Start()
    {
        _startSize = GC.GetAllocatedBytesForCurrentThread();
        _start = Stopwatch.GetTimestamp();
    }

    /// <summary>Ends a stage, and starts the next one.</summary>
    /// <param name="stage">The name of the stage that ends.</param>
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

    /// <summary>
    /// Finds the usual time of a stage. A single slow round does not have an influence.
    /// </summary>
    /// <param name="stage">The name of the stage.</param>
    /// <returns>The time in milliseconds.</returns>
    public double FindTime(string stage)
    {
        return FindMedian(_times[stage]);
    }

    /// <summary>Finds the memory that a stage usually allocates.</summary>
    /// <param name="stage">The name of the stage.</param>
    /// <returns>The size in kilobytes.</returns>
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
