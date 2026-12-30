using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace HyperText.Benchmarks;

internal sealed class BenchmarkOptions
{
    public const string Usage = """
        Usage: html-benchmarks <message directory> [<message directory> ...] [options]

        Measures the time and the memory that operations on HTML messages need.
        The input consists of the .eml and .html files in the directories. The output only contains totals.

        --kind <kind>: what to measure (trees if not given)
            trees: operations on the trees of all messages, such as parsing, copying and changing
            pages: the stages between a message and its first picture, for each message
            typing: the time between an input of the user and the next picture, for each message
        --count <count>: how many files to use, evenly spread over all of them (2000 if not given)
        --seconds <count>: how long to repeat each operation on trees (1 if not given)
        """;

    private const int DefaultFileCount = 2_000;
    private const int DefaultSeconds = 1;
    private const int MaximumFileCount = 1_000_000;
    private const int MaximumSeconds = 3_600;

    public ImmutableArray<string> Directories { get; }

    public int FileCount { get; }

    public TimeSpan Duration { get; }

    public BenchmarkKind Kind { get; }

    public BenchmarkOptions(ImmutableArray<string> directories, int fileCount, TimeSpan duration, BenchmarkKind kind = BenchmarkKind.Trees)
    {
        Directories = directories;
        FileCount = fileCount;
        Duration = duration;
        Kind = kind;
    }

    public static bool Parse(string[] arguments, [NotNullWhen(true)] out BenchmarkOptions? options, [NotNullWhen(false)] out string? problem)
    {
        options = null;
        problem = null;
        var directories = new List<string>();
        var fileCount = DefaultFileCount;
        var seconds = DefaultSeconds;
        var kind = BenchmarkKind.Trees;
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
                "--kind" => ParseKind(value, out kind),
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

        options = new BenchmarkOptions([.. directories], fileCount, TimeSpan.FromSeconds(seconds), kind);
        return true;
    }

    private static bool ParseKind(string text, out BenchmarkKind kind)
    {
        switch (text)
        {
            case "trees":
                kind = BenchmarkKind.Trees;
                return true;
            case "pages":
                kind = BenchmarkKind.Pages;
                return true;
            case "typing":
                kind = BenchmarkKind.Typing;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    private static bool ParseCount(string text, int maximum, out int count)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count >= 1
            && count <= maximum;
    }
}
