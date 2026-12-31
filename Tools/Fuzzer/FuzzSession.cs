using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using HyperText.Fuzzer.Styles;

namespace HyperText.Fuzzer;

// Runs all cases on several threads, and notices a case that never ends.
internal sealed class FuzzSession
{
    // The parser stops by itself at the time limit. If it does not, it is stuck. The longer time
    // allows for a computer that is busy.
    private const int StuckFactor = 3;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private readonly FuzzerOptions _options;
    private readonly TextWriter _output;
    private readonly FuzzReport _report;

    public FuzzSession(FuzzerOptions options, TextWriter output)
    {
        _options = options;
        _output = output;
        var failures = new FailureStore(options.FailureDirectory);
        _report = new FuzzReport(failures, output);
    }

    public ExitCode Run()
    {
        var startTime = Stopwatch.GetTimestamp();
        var factory = CreateFactory();
        _output.WriteLine($"{factory.SeedFileCount} seed files");
        var workers = StartWorkers(factory);
        foreach (var worker in workers)
        {
            while (!worker.Wait(CheckInterval))
            {
                if (ReportStuckCase(workers))
                {
                    return ExitCode.FailureFound;
                }
            }
        }

        var time = Stopwatch.GetElapsedTime(startTime);
        _output.WriteLine($"{_report.CaseCount} cases, {_report.FailureCount} failures, deepest tree {_report.MaximumDepth}, {time.TotalSeconds:F0} seconds");
        return _report.FailureCount == 0
            ? ExitCode.Success
            : ExitCode.FailureFound;
    }

    private CaseFactory CreateFactory()
    {
        return _options.Kind switch
        {
            InputKind.Html => new MessageCaseFactory(new SeedSource(_options.SeedDirectories)),
            InputKind.Css => new StyleCaseFactory(new StyleSeedSource(_options.SeedDirectories)),
            _ => throw new InvalidOperationException($"The kind {_options.Kind} is not supported."),
        };
    }

    private List<FuzzWorker> StartWorkers(CaseFactory factory)
    {
        var queue = new CaseQueue(_options.FirstNumber, _options.CaseCount);
        var runner = new CaseRunner(_options.TimeLimit);
        var workers = new List<FuzzWorker>();
        for (var i = 0; i < _options.ThreadCount; i++)
        {
            var worker = new FuzzWorker(queue, factory, runner, _report);
            worker.Start();
            workers.Add(worker);
        }

        return workers;
    }

    private bool ReportStuckCase(List<FuzzWorker> workers)
    {
        foreach (var worker in workers)
        {
            if (worker.FindStuckCase(_options.TimeLimit * StuckFactor) is { } fuzzCase)
            {
                _report.Add(fuzzCase, new CaseResult("The case never ends.", 0));
                return true;
            }
        }

        return false;
    }
}
