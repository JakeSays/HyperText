using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using HyperText.Fuzzer;

namespace HyperText.Benchmarks;

// The benchmarks for HyperText itself
internal static class HtmlBenchmarks
{
    private const string InputName = "messages";

    private const string Usage = """
        Usage: html-benchmarks <message directory> [<message directory> ...] [options]

        Measures the time and the memory that operations on HTML messages need.
        The input consists of the .eml and .html files in the directories.
        The output only contains totals.

        --kind <kind>: what to measure (trees if not given)
            trees: operations on the trees of all messages, such as parsing, copying and changing
            pages: the stages between a message and its first picture, for each message
            typing: the time between an input of the user and the next picture, for each message
        --count <count>: how many files to use, evenly spread over all of them (2000 if not given)
        --seconds <count>: how long to repeat each operation on trees (1 if not given)
        """;

    public static readonly Benchmark Trees = new MessageBenchmark("trees", MeasureTrees);
    public static readonly Benchmark Pages = new MessageBenchmark("pages", MeasurePages);
    public static readonly Benchmark Typing = new MessageBenchmark("typing", MeasureTyping);
    public static readonly BenchmarkDescription Description = new(Usage, [Trees, Pages, Typing]);

    private static void MeasureTrees(ImmutableArray<Seed> messages, TimeSpan duration, TextWriter output)
    {
        new BenchmarkSession(new BenchmarkInput(messages), duration, output).Run();

        // A long message shows whether an operation slows down with the size of the tree.
        output.WriteLine();
        output.WriteLine("The largest message:");
        var largest = messages.MaxBy(static message => message.Bytes.Length);
        new BenchmarkSession(new BenchmarkInput([largest!]), duration, output).Run();
    }

    private static void MeasurePages(ImmutableArray<Seed> messages, TimeSpan duration, TextWriter output)
    {
        var pages = new PageBenchmark();
        InputSeries.Measure(InputName, messages, pages.Measure, output);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{(double)pages.ElementCount / pages.StyleCount:F1} elements share a style on average."));
    }

    private static void MeasureTyping(ImmutableArray<Seed> messages, TimeSpan duration, TextWriter output)
    {
        InputSeries.Measure(InputName, messages, new TypingBenchmark().Measure, output);
    }
}
