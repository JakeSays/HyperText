namespace HyperText.Fuzzer;

internal sealed class CaseResult
{
    // Null if the case passed.
    public string? Problem { get; }

    public int MaximumDepth { get; }

    public CaseResult(string? problem, int maximumDepth)
    {
        Problem = problem;
        MaximumDepth = maximumDepth;
    }
}
