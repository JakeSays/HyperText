using System.IO;

namespace HyperText.Benchmarks;

/// <summary>Something that the tool can measure.</summary>
public abstract class Benchmark
{
    /// <summary>The word for the option "--kind".</summary>
    public string Name { get; }

    /// <summary>Creates a benchmark.</summary>
    /// <param name="name">The word for the option "--kind".</param>
    protected Benchmark(string name)
    {
        Name = name;
    }

    /// <summary>Measures the files in the directories.</summary>
    /// <param name="options">The options. All directories in them exist.</param>
    /// <param name="output">The target for the results.</param>
    /// <param name="errors">The target for problems.</param>
    /// <returns>The result for the operating system.</returns>
    public abstract ExitCode Run(BenchmarkOptions options, TextWriter output, TextWriter errors);
}
