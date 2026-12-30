using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace HyperText.Fuzzer;

internal sealed class FuzzerOptions
{
    public const string Usage = """
        Usage: html-fuzzer <failure directory> [<seed directory> ...] [options]

        Changes HTML messages or style sheets at random, and checks that the parser creates a valid result in time.
        The seeds are all .eml and .html files in the seed directories, or built-in messages if there are none.
        Style sheets also come from .css files.
        The input of a failed case is saved in the failure directory. It can contain text of a seed.

        --kind <html|css>: whether to change messages or style sheets (html if not given)
        --first <number>: the number of the first case (1 if not given), which decides what is random
        --count <count>: how many cases to run (100000 if not given)
        --threads <count>: how many cases to run at the same time (half of the processors if not given)
        --seconds <count>: the time limit for a case (10 if not given)
        """;

    private const int DefaultCaseCount = 100_000;
    private const int DefaultSeconds = 10;
    private const int MaximumThreadCount = 256;
    private const int MaximumSeconds = 3_600;

    // The sum of the first number and the count has to be a valid number too.
    private const int MaximumNumber = 1_000_000_000;

    public string FailureDirectory { get; }

    public ImmutableArray<string> SeedDirectories { get; }

    public InputKind Kind { get; }

    public int FirstNumber { get; }

    public int CaseCount { get; }

    public int ThreadCount { get; }

    public TimeSpan TimeLimit { get; }

    public FuzzerOptions(
        string failureDirectory,
        ImmutableArray<string> seedDirectories,
        InputKind kind,
        int firstNumber,
        int caseCount,
        int threadCount,
        TimeSpan timeLimit)
    {
        FailureDirectory = failureDirectory;
        SeedDirectories = seedDirectories;
        Kind = kind;
        FirstNumber = firstNumber;
        CaseCount = caseCount;
        ThreadCount = threadCount;
        TimeLimit = timeLimit;
    }

    public static bool Parse(string[] arguments, [NotNullWhen(true)] out FuzzerOptions? options, [NotNullWhen(false)] out string? problem)
    {
        options = null;
        problem = null;
        var directories = new List<string>();
        var kind = InputKind.Html;
        var firstNumber = 1;
        var caseCount = DefaultCaseCount;
        var threadCount = Math.Max(1, Environment.ProcessorCount / 2);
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
                "--kind" => ParseKind(value, out kind),
                "--first" => ParseCount(value, MaximumNumber, out firstNumber),
                "--count" => ParseCount(value, MaximumNumber, out caseCount),
                "--threads" => ParseCount(value, MaximumThreadCount, out threadCount),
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
            problem = "A directory for the failures is needed.";
            return false;
        }

        var timeLimit = TimeSpan.FromSeconds(seconds);
        options = new FuzzerOptions(directories[0], [.. directories[1..]], kind, firstNumber, caseCount, threadCount, timeLimit);
        return true;
    }

    private static bool ParseKind(string text, out InputKind kind)
    {
        switch (text)
        {
            case "html":
                kind = InputKind.Html;
                return true;
            case "css":
                kind = InputKind.Css;
                return true;
            default:
                kind = InputKind.Html;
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
