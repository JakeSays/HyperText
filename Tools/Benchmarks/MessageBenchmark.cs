using System;
using System.Collections.Immutable;
using System.IO;
using HyperText.Fuzzer;

namespace HyperText.Benchmarks;

// Measures something for the HTML of messages.
internal sealed class MessageBenchmark : Benchmark
{
    private readonly Action<ImmutableArray<Seed>, TimeSpan, TextWriter> _measure;

    // The arguments of the function are the messages, the time for each operation, and the output.
    public MessageBenchmark(string name, Action<ImmutableArray<Seed>, TimeSpan, TextWriter> measure)
        : base(name)
    {
        _measure = measure;
    }

    public override ExitCode Run(BenchmarkOptions options, TextWriter output, TextWriter errors)
    {
        var messages = ReadMessages(options);
        if (messages.IsEmpty)
        {
            errors.WriteLine("The files do not contain any HTML.");
            return ExitCode.InvalidArguments;
        }

        _measure(messages, options.Duration, output);
        return ExitCode.Success;
    }

    private static ImmutableArray<Seed> ReadMessages(BenchmarkOptions options)
    {
        var messages = ImmutableArray.CreateBuilder<Seed>();
        foreach (var path in InputSeries.SelectFiles(Seed.FindFiles(options.Directories), options.FileCount))
        {
            if (Seed.Read(path) is { } message)
            {
                messages.Add(message);
            }
        }

        return messages.ToImmutable();
    }
}
