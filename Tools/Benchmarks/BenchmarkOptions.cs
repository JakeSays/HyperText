using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Std.Html.Benchmarks;

internal sealed class BenchmarkOptions
{
    public const string Usage = """
        Usage: html-benchmarks <message directory> [<message directory> ...] [options]

        Measures the time and the memory that operations on HTML messages need.
        The input consists of the .eml and .html files in the directories. The output only contains totals.

        --count <count>: how many files to use, evenly spread over all of them (2000 if not given)
        --seconds <count>: how long to repeat each operation (1 if not given)
        """;

    private const int DefaultFileCount = 2_000;
    private const int DefaultSeconds = 1;
    private const int MaximumFileCount = 1_000_000;
    private const int MaximumSeconds = 3_600;

    public ImmutableArray<string> Directories { get; }

    public int FileCount { get; }

    public TimeSpan Duration { get; }

    public BenchmarkOptions(ImmutableArray<string> directories, int fileCount, TimeSpan duration)
    {
        Directories = directories;
        FileCount = fileCount;
        Duration = duration;
    }

    public static bool Parse(string[] arguments, [NotNullWhen(true)] out BenchmarkOptions? options, [NotNullWhen(false)] out string? problem)
    {
        options = null;
        problem = null;
        var directories = new List<string>();
        var fileCount = DefaultFileCount;
        var seconds = DefaultSeconds;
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
            problem = "A directory with messages is needed.";
            return false;
        }

        options = new BenchmarkOptions([.. directories], fileCount, TimeSpan.FromSeconds(seconds));
        return true;
    }

    private static bool ParseCount(string text, int maximum, out int count)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count >= 1
            && count <= maximum;
    }
}
