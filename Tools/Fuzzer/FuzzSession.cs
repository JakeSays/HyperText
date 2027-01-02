using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace HyperText.Fuzzer;

/// <summary>Runs all cases on several threads, and notices a case that never ends.</summary>
public sealed class FuzzSession
{
    // The parser stops by itself at the time limit. If it does not, it is stuck. The longer time
    // allows for a computer that is busy.
    private const int StuckFactor = 3;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private readonly FuzzerOptions _options;
    private readonly TextWriter _output;
    private readonly FuzzReport _report;

    /// <summary>Creates a session.</summary>
    /// <param name="options">The options.</param>
    /// <param name="output">The target for the results.</param>
    public FuzzSession(FuzzerOptions options, TextWriter output)
    {
        _options = options;
        _output = output;
        var failures = new FailureStore(options.FailureDirectory);
        _report = new FuzzReport(failures, output);
    }

    /// <summary>Runs all cases, and prints a summary.</summary>
    /// <returns>The result for the operating system.</returns>
    public ExitCode Run()
    {
        var startTime = Stopwatch.GetTimestamp();
        var factory = _options.Kind.CreateFactory(_options.SeedDirectories);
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
