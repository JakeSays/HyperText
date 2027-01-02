using System.Collections.Immutable;

namespace HyperText.Benchmarks;

/// <summary>
/// Everything that is different in each program with benchmarks. Another repository can have one
/// for its own libraries, which uses the rest of this one.
/// </summary>
public sealed class BenchmarkDescription
{
    /// <summary>The help text.</summary>
    public string Usage { get; }

    /// <summary>The benchmarks. The first one is the default.</summary>
    public ImmutableArray<Benchmark> Benchmarks { get; }

    /// <summary>Creates a description.</summary>
    /// <param name="usage">The help text.</param>
    /// <param name="benchmarks">The benchmarks. The first one is the default.</param>
    public BenchmarkDescription(string usage, ImmutableArray<Benchmark> benchmarks)
    {
        Usage = usage;
        Benchmarks = benchmarks;
    }
}
