using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using HyperText.Fuzzer;

namespace HyperText.Benchmarks;

internal sealed class BenchmarkTool
{
    private readonly TextWriter _output;
    private readonly TextWriter _errors;

    public BenchmarkTool(TextWriter output, TextWriter errors)
    {
        _output = output;
        _errors = errors;
    }

    public ExitCode Run(string[] arguments)
    {
        if (!BenchmarkOptions.Parse(arguments, out var options, out var problem))
        {
            _errors.WriteLine(problem);
            _errors.WriteLine(BenchmarkOptions.Usage);
            return ExitCode.InvalidArguments;
        }

        return Run(options);
    }

    public ExitCode Run(BenchmarkOptions options)
    {
        foreach (var directory in options.Directories)
        {
            if (!Directory.Exists(directory))
            {
                _errors.WriteLine($"The directory does not exist: {directory}");
                return ExitCode.InvalidArguments;
            }
        }

        var messages = ReadMessages(options);
        if (messages.IsEmpty)
        {
            _errors.WriteLine("The files do not contain any HTML.");
            return ExitCode.InvalidArguments;
        }

        switch (options.Kind)
        {
            case BenchmarkKind.Trees:
                MeasureTrees(messages, options.Duration);

                // A long message shows whether an operation slows down with the size of the tree.
                _output.WriteLine();
                _output.WriteLine("The largest message:");
                var largest = messages.MaxBy(message => message.Bytes.Length);
                MeasureTrees([largest!], options.Duration);
                break;
            case BenchmarkKind.Pages:
                var pages = new PageBenchmark();
                MeasureMessages(messages, pages.Measure);
                _output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{(double)pages.ElementCount / pages.StyleCount:F1} elements share a style on average."));
                break;
            case BenchmarkKind.Typing:
                MeasureMessages(messages, new TypingBenchmark().Measure);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(options), options.Kind, "The kind is not defined.");
        }

        return ExitCode.Success;
    }

    private void MeasureTrees(ImmutableArray<Seed> messages, TimeSpan duration)
    {
        var input = new BenchmarkInput(messages);
        var session = new BenchmarkSession(input, duration, _output);
        session.Run();
    }

    // Measures one message after the other.
    private void MeasureMessages(ImmutableArray<Seed> messages, Func<Seed, StageClock?> measure)
    {
        // The first messages also need the time of the compiler and of loading the fonts.
        const int WarmUpCount = 10;
        foreach (var message in messages.Take(WarmUpCount))
        {
            measure(message);
        }

        var table = new TimeTable();
        foreach (var message in messages)
        {
            if (measure(message) is { } clock)
            {
                table.Add(clock);
            }
        }

        _output.WriteLine($"{table.MessageCount} messages, times in milliseconds");
        table.Write(_output);
    }

    private static ImmutableArray<Seed> ReadMessages(BenchmarkOptions options)
    {
        var paths = Seed.FindFiles(options.Directories);
        var count = Math.Min(options.FileCount, paths.Count);
        var messages = ImmutableArray.CreateBuilder<Seed>(count);
        for (var i = 0; i < count; i++)
        {
            // The files are sorted, so equal steps find messages of all ages and from all
            // directories.
            var index = (long)i * paths.Count / count;
            if (Seed.Read(paths[(int)index]) is { } message)
            {
                messages.Add(message);
            }
        }

        return messages.ToImmutable();
    }
}
