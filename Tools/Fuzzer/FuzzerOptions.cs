using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace HyperText.Fuzzer;

/// <summary>The arguments of the program.</summary>
public sealed class FuzzerOptions
{
    private const int DefaultCaseCount = 100_000;
    private const int DefaultSeconds = 10;
    private const int MaximumThreadCount = 256;
    private const int MaximumSeconds = 3_600;

    // The sum of the first number and the count has to be a valid number too.
    private const int MaximumNumber = 1_000_000_000;

    /// <summary>The directory for the inputs of failed cases.</summary>
    public string FailureDirectory { get; }

    /// <summary>
    /// The directories with the files that the cases are made from, or an empty list.
    /// </summary>
    public ImmutableArray<string> SeedDirectories { get; }

    /// <summary>The language of the input.</summary>
    public InputKind Kind { get; }

    /// <summary>The number of the first case.</summary>
    public int FirstNumber { get; }

    /// <summary>The number of cases to run.</summary>
    public int CaseCount { get; }

    /// <summary>The number of cases that run at the same time.</summary>
    public int ThreadCount { get; }

    /// <summary>The time limit for a single case.</summary>
    public TimeSpan TimeLimit { get; }

    /// <summary>Creates options from single values, for example for a test.</summary>
    /// <param name="failureDirectory">The directory for the inputs of failed cases.</param>
    /// <param name="seedDirectories">The directories with the files for the cases.</param>
    /// <param name="kind">The language of the input.</param>
    /// <param name="firstNumber">The number of the first case.</param>
    /// <param name="caseCount">The number of cases to run.</param>
    /// <param name="threadCount">The number of cases that run at the same time.</param>
    /// <param name="timeLimit">The time limit for a single case.</param>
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

    /// <summary>Reads the arguments.</summary>
    /// <param name="arguments">The arguments of the program.</param>
    /// <param name="kinds">The possible languages. The first one is the default.</param>
    /// <param name="options">The options, or null if an argument is wrong.</param>
    /// <param name="problem">The description of the problem, or null.</param>
    /// <returns>True if the arguments are correct.</returns>
    public static bool Parse(
        string[] arguments,
        ImmutableArray<InputKind> kinds,
        [NotNullWhen(true)] out FuzzerOptions? options,
        [NotNullWhen(false)] out string? problem)
    {
        options = null;
        problem = null;
        var directories = new List<string>();
        var kind = kinds[0];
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
                "--kind" => FindKind(kinds, value, ref kind),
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

    private static bool FindKind(ImmutableArray<InputKind> kinds, string name, ref InputKind kind)
    {
        foreach (var candidate in kinds)
        {
            if (candidate.Name == name)
            {
                kind = candidate;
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
