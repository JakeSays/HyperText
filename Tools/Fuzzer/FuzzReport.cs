using System;
using System.IO;
using System.Threading;

namespace HyperText.Fuzzer;

// Collects the results of all threads.
internal sealed class FuzzReport
{
    // One defect usually fails many cases, and a few of them are enough to find it.
    private const int MaximumFailureCount = 20;

    private readonly Lock _lock = new();
    private readonly FailureStore _failures;
    private readonly TextWriter _output;

    public int CaseCount { get; private set; }

    public int FailureCount { get; private set; }

    public int MaximumDepth { get; private set; }

    public FuzzReport(FailureStore failures, TextWriter output)
    {
        _failures = failures;
        _output = output;
    }

    // The result is false after so many failures that more of them would not help.
    public bool Add(FuzzCase fuzzCase, CaseResult result)
    {
        lock (_lock)
        {
            CaseCount++;
            MaximumDepth = Math.Max(MaximumDepth, result.MaximumDepth);
            if (result.Problem is { } problem)
            {
                FailureCount++;
                _failures.Save(fuzzCase, problem);
                _output.WriteLine($"Case {fuzzCase.Number} failed. {problem}");
            }

            return FailureCount < MaximumFailureCount;
        }
    }
}
