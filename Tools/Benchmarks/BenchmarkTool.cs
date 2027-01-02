using System.IO;

namespace HyperText.Benchmarks;

/// <summary>A program that runs one of its benchmarks.</summary>
public sealed class BenchmarkTool
{
    private readonly TextWriter _output;
    private readonly TextWriter _errors;
    private readonly BenchmarkDescription _description;

    /// <summary>Creates the program.</summary>
    /// <param name="output">The target for the results.</param>
    /// <param name="errors">The target for problems and for the help text.</param>
    /// <param name="description">The benchmarks and the help text.</param>
    public BenchmarkTool(TextWriter output, TextWriter errors, BenchmarkDescription description)
    {
        _output = output;
        _errors = errors;
        _description = description;
    }

    /// <summary>Reads the arguments, and runs the selected benchmark.</summary>
    /// <param name="arguments">The arguments of the program.</param>
    /// <returns>The result for the operating system.</returns>
    public ExitCode Run(string[] arguments)
    {
        if (!BenchmarkOptions.Parse(arguments, _description.Benchmarks, out var options, out var problem))
        {
            _errors.WriteLine(problem);
            _errors.WriteLine(_description.Usage);
            return ExitCode.InvalidArguments;
        }

        return Run(options);
    }

    /// <summary>Runs the selected benchmark.</summary>
    /// <param name="options">The options.</param>
    /// <returns>The result for the operating system.</returns>
    public ExitCode Run(BenchmarkOptions options)
    {
        foreach (var directory in options.Directories)
        {
            if (!Directory.Exists(directory))
            {
                _errors.WriteLine($"The directory does not exist: {directory}");
                return ExitCode.InvalidArguments;
            }
        }

        return options.Benchmark.Run(options, _output, _errors);
    }
}
