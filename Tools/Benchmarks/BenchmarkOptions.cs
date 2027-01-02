using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace HyperText.Benchmarks;

/// <summary>The arguments of the program.</summary>
public sealed class BenchmarkOptions
{
    private const int DefaultFileCount = 2_000;
    private const int DefaultSeconds = 1;
    private const int MaximumFileCount = 1_000_000;
    private const int MaximumSeconds = 3_600;

    /// <summary>The directories with the files to measure.</summary>
    public ImmutableArray<string> Directories { get; }

    /// <summary>The largest number of files.</summary>
    public int FileCount { get; }

    /// <summary>How long a benchmark repeats each measurement, if it does this.</summary>
    public TimeSpan Duration { get; }

    /// <summary>The selected benchmark.</summary>
    public Benchmark Benchmark { get; }

    /// <summary>Creates options from single values, for example for a test.</summary>
    /// <param name="directories">The directories with the files to measure.</param>
    /// <param name="fileCount">The largest number of files.</param>
    /// <param name="duration">How long a benchmark repeats each measurement.</param>
    /// <param name="benchmark">The selected benchmark.</param>
    public BenchmarkOptions(ImmutableArray<string> directories, int fileCount, TimeSpan duration, Benchmark benchmark)
    {
        Directories = directories;
        FileCount = fileCount;
        Duration = duration;
        Benchmark = benchmark;
    }

    /// <summary>Reads the arguments.</summary>
    /// <param name="arguments">The arguments of the program.</param>
    /// <param name="benchmarks">The possible benchmarks. The first one is the default.</param>
    /// <param name="options">The options, or null if an argument is wrong.</param>
    /// <param name="problem">The description of the problem, or null.</param>
    /// <returns>True if the arguments are correct.</returns>
    public static bool Parse(
        string[] arguments,
        ImmutableArray<Benchmark> benchmarks,
        [NotNullWhen(true)] out BenchmarkOptions? options,
        [NotNullWhen(false)] out string? problem)
    {
        options = null;
        problem = null;
        var directories = new List<string>();
        var fileCount = DefaultFileCount;
        var seconds = DefaultSeconds;
        var benchmark = benchmarks[0];
        for (var i = 0; i < arguments.Length; i++)
        {
            var argument = arguments[i];
            if (!argument.StartsWith('-'))
            {
                directories.Add(argument);
                continue;
            }

            i++;
            var value = i < arguments.Length
                ? arguments[i]
                : "";
            var isValid = argument switch
            {
                "--count" => ParseCount(value, MaximumFileCount, out fileCount),
                "--seconds" => ParseCount(value, MaximumSeconds, out seconds),
                "--kind" => FindBenchmark(benchmarks, value, ref benchmark),
                _ => false,
            };
            if (!isValid)
            {
                problem = $"The option is unknown or its value is invalid: {argument} {value}";
                return false;
            }
        }

        if (directories.Count == 0)
        {
            problem = "A directory with files is needed.";
            return false;
        }

        options = new BenchmarkOptions([.. directories], fileCount, TimeSpan.FromSeconds(seconds), benchmark);
        return true;
    }

    private static bool FindBenchmark(ImmutableArray<Benchmark> benchmarks, string name, ref Benchmark benchmark)
    {
        foreach (var candidate in benchmarks)
        {
            if (candidate.Name == name)
            {
                benchmark = candidate;
                return true;
            }
        }

        return false;
    }

    private static bool ParseCount(string text, int maximum, out int count)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count >= 1
            && count <= maximum;
    }
}
