using System.IO;

namespace HyperText.Fuzzer;

/// <summary>A program that changes input at random and checks the results of a parser.</summary>
public sealed class FuzzerTool
{
    private readonly TextWriter _output;
    private readonly TextWriter _errors;
    private readonly FuzzerDescription _description;

    /// <summary>Creates the program.</summary>
    /// <param name="output">The target for the results.</param>
    /// <param name="errors">The target for problems and for the help text.</param>
    /// <param name="description">The languages and the help text.</param>
    public FuzzerTool(TextWriter output, TextWriter errors, FuzzerDescription description)
    {
        _output = output;
        _errors = errors;
        _description = description;
    }

    /// <summary>Reads the arguments, and runs all cases.</summary>
    /// <param name="arguments">The arguments of the program.</param>
    /// <returns>The result for the operating system.</returns>
    public ExitCode Run(string[] arguments)
    {
        if (!FuzzerOptions.Parse(arguments, _description.Kinds, out var options, out var problem))
        {
            _errors.WriteLine(problem);
            _errors.WriteLine(_description.Usage);
            return ExitCode.InvalidArguments;
        }

        foreach (var directory in options.SeedDirectories)
        {
            if (!Directory.Exists(directory))
            {
                _errors.WriteLine($"The directory does not exist: {directory}");
                return ExitCode.InvalidArguments;
            }
        }

        var session = new FuzzSession(options, _output);
        return session.Run();
    }
}
