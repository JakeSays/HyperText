namespace HyperText.Fuzzer;

// Creates cases from their numbers. The same number produces the same case, as long as the seeds do
// not change. Several threads use a factory at the same time.
internal abstract class CaseFactory
{
    // The number of files that the cases are made from
    public abstract int SeedFileCount { get; }

    public abstract FuzzCase Create(int number);
}
