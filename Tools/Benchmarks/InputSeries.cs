using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace HyperText.Benchmarks;

/// <summary>
/// Measures the same stages for many messages or files, one after the other.
/// </summary>
public static class InputSeries
{
    /// <summary>
    /// Selects a part of the files with equal steps. The files are sorted, so the result contains
    /// files of all ages and from all directories.
    /// </summary>
    /// <param name="paths">All files.</param>
    /// <param name="maximumCount">The largest number of results.</param>
    /// <returns>The selected files.</returns>
    public static ImmutableArray<string> SelectFiles(List<string> paths, int maximumCount)
    {
        var count = Math.Min(maximumCount, paths.Count);
        var selected = ImmutableArray.CreateBuilder<string>(count);
        for (var i = 0; i < count; i++)
        {
            var index = (long)i * paths.Count / count;
            selected.Add(paths[(int)index]);
        }

        return selected.MoveToImmutable();
    }

    /// <summary>Measures all inputs, and prints a table with the times of the stages.</summary>
    /// <typeparam name="TInput">The type of an input, for example a path.</typeparam>
    /// <param name="name">The word for the inputs, for example "files".</param>
    /// <param name="inputs">The inputs.</param>
    /// <param name="measure">
    /// Measures a single input. The result is null for an input that does not count.
    /// </param>
    /// <param name="output">The target for the table.</param>
    public static void Measure<TInput>(string name, ImmutableArray<TInput> inputs, Func<TInput, StageClock?> measure, TextWriter output)
    {
        // The first ones also need the time of the compiler and of loading the fonts.
        const int WarmUpCount = 10;
        foreach (var input in inputs.Take(WarmUpCount))
        {
            measure(input);
        }

        var table = new TimeTable();
        foreach (var input in inputs)
        {
            if (measure(input) is { } clock)
            {
                table.Add(clock);
            }
        }

        output.WriteLine($"{table.MessageCount} {name}, times in milliseconds");
        table.Write(output);
    }
}
