using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HyperText.Benchmarks;

// The times of the same stages for many messages. A few messages are much slower than all others,
// so the average alone would not be enough.
internal sealed class TimeTable
{
    private readonly Dictionary<string, List<double>> _times = [];
    private readonly Dictionary<string, List<double>> _sizes = [];
    private readonly List<string> _stages = [];

    public int MessageCount { get; private set; }

    public void Add(StageClock clock)
    {
        MessageCount++;
        foreach (var stage in clock.Stages)
        {
            if (!_times.TryGetValue(stage, out var times))
            {
                times = [];
                _times.Add(stage, times);
                _sizes.Add(stage, []);
                _stages.Add(stage);
            }

            times.Add(clock.FindTime(stage));
            _sizes[stage].Add(clock.FindSize(stage));
        }
    }

    // All times are in milliseconds, and the memory for the median message is in kilobytes.
    public void Write(TextWriter output)
    {
        const double Half = 0.5;
        const double NearlyAll = 0.95;
        WriteLine(output, $"{"",-20}{"median",10}{"95 %",10}{"slowest",10}{"total",12}{"KB",10}");
        foreach (var stage in _stages)
        {
            var times = _times[stage];
            times.Sort();
            var sizes = _sizes[stage];
            sizes.Sort();
            WriteLine(output, $"{stage,-20}{FindPart(times, Half),10:F2}{FindPart(times, NearlyAll),10:F2}{times[^1],10:F2}{times.Sum(),12:F1}{FindPart(sizes, Half),10:F0}");
        }
    }

    // The value that this part of the messages does not exceed
    private static double FindPart(List<double> sortedValues, double part)
    {
        var index = (int)(sortedValues.Count * part);
        return sortedValues[int.Min(index, sortedValues.Count - 1)];
    }

    private static void WriteLine(TextWriter output, FormattableString line)
    {
        output.WriteLine(line.ToString(CultureInfo.InvariantCulture));
    }
}
