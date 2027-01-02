namespace HyperText.Fuzzer;

/// <summary>
/// Creates cases from their numbers. The same number produces the same case, as long as the seeds
/// do not change. Several threads use a factory at the same time.
/// </summary>
public abstract class CaseFactory
{
    /// <summary>The number of files that the cases are made from.</summary>
    public abstract int SeedFileCount { get; }

    /// <summary>Creates a case.</summary>
    /// <param name="number">The number of the case.</param>
    /// <returns>The case.</returns>
    public abstract FuzzCase Create(int number);
}
