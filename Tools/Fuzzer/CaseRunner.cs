using System;
using System.Threading;

namespace HyperText.Fuzzer;

// Checks one case after the other, each with the same time limit.
internal sealed class CaseRunner
{
    private readonly TimeSpan _timeLimit;

    public CaseRunner(TimeSpan timeLimit)
    {
        _timeLimit = timeLimit;
    }

    public CaseResult Run(FuzzCase fuzzCase)
    {
        try
        {
            using var cancellation = new CancellationTokenSource(_timeLimit);
            return fuzzCase.Check(cancellation.Token);
        }
        catch (Exception exception)
        {
            // Any exception at all is a defect of the parser.
            return new CaseResult(exception.ToString(), 0);
        }
    }
}
