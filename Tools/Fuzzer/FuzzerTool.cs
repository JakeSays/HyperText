using System.IO;

namespace HyperText.Fuzzer;

internal sealed class FuzzerTool
{
    private readonly TextWriter _output;
    private readonly TextWriter _errors;

    public FuzzerTool(TextWriter output, TextWriter errors)
    {
        _output = output;
        _errors = errors;
    }

    public ExitCode Run(string[] arguments)
    {
        if (!FuzzerOptions.Parse(arguments, out var options, out var problem))
        {
            _errors.WriteLine(problem);
            _errors.WriteLine(FuzzerOptions.Usage);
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
