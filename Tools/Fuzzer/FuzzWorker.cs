using System;
using System.Diagnostics;
using System.Threading;

namespace HyperText.Fuzzer;

// A thread that runs one case after another.
internal sealed class FuzzWorker
{
    private readonly CaseQueue _queue;
    private readonly CaseFactory _factory;
    private readonly CaseRunner _runner;
    private readonly FuzzReport _report;
    private readonly Thread _thread;
    private volatile FuzzCase? _currentCase;
    private long _startTime;

    public FuzzWorker(CaseQueue queue, CaseFactory factory, CaseRunner runner, FuzzReport report)
    {
        _queue = queue;
        _factory = factory;
        _runner = runner;
        _report = report;

        // The program can end while a background thread is stuck.
        _thread = new Thread(RunCases)
        {
            IsBackground = true,
        };
    }

    public void Start()
    {
        _thread.Start();
    }

    // The result is true if the thread has ended.
    public bool Wait(TimeSpan time)
    {
        return _thread.Join(time);
    }

    // The result is null if the current case did not start longer ago than the limit.
    public FuzzCase? FindStuckCase(TimeSpan limit)
    {
        var fuzzCase = _currentCase;
        var startTime = Volatile.Read(ref _startTime);
        return Stopwatch.GetElapsedTime(startTime) > limit
            ? fuzzCase
            : null;
    }

    private void RunCases()
    {
        var canContinue = true;
        while (canContinue && _queue.GetNext(out var number))
        {
            var fuzzCase = _factory.Create(number);

            // In this order, a new case never appears together with the time of the last one.
            Volatile.Write(ref _startTime, Stopwatch.GetTimestamp());
            _currentCase = fuzzCase;
            var result = _runner.Run(fuzzCase);
            _currentCase = null;
            canContinue = _report.Add(fuzzCase, result);
        }
    }
}
