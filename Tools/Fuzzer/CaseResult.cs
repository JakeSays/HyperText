namespace HyperText.Fuzzer;

/// <summary>The result of one case.</summary>
public sealed class CaseResult
{
    /// <summary>The description of the problem, or null if the case passed.</summary>
    public string? Problem { get; }

    /// <summary>The depth of the tree that the parser created.</summary>
    public int MaximumDepth { get; }

    /// <summary>Creates a result.</summary>
    /// <param name="problem">The description of the problem, or null if the case passed.</param>
    /// <param name="maximumDepth">The depth of the tree that the parser created.</param>
    public CaseResult(string? problem, int maximumDepth)
    {
        Problem = problem;
        MaximumDepth = maximumDepth;
    }
}
