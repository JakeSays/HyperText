using System.IO;

namespace Std.Html.TableGenerator;

internal sealed class GeneratorTool
{
    public const string Usage = """
        Usage: table-generator [--check] <repository directory>

        Creates the C# tables from the files in Tools/TableGenerator/Definitions.

        --check  Change nothing, and report the tables that do not match their definitions.
        """;

    private const string CheckOption = "--check";

    private readonly TextWriter _output;
    private readonly TextWriter _errors;

    public GeneratorTool(TextWriter output, TextWriter errors)
    {
        _output = output;
        _errors = errors;
    }

    public ExitCode Run(string[] arguments)
    {
        switch (arguments)
        {
            case [CheckOption, var directory]:
                return Process(directory, true);
            case [var directory] when directory is not CheckOption:
                return Process(directory, false);
            default:
                _errors.WriteLine(Usage);
                return ExitCode.InvalidArguments;
        }
    }

    private ExitCode Process(string repositoryDirectory, bool checksOnly)
    {
        try
        {
            return CompareFiles(repositoryDirectory, checksOnly);
        }
        catch (IOException exception)
        {
            _errors.WriteLine(exception.Message);
            return ExitCode.InvalidDefinition;
        }
        catch (InvalidDataException exception)
        {
            _errors.WriteLine(exception.Message);
            return ExitCode.InvalidDefinition;
        }
    }

    private ExitCode CompareFiles(string repositoryDirectory, bool checksOnly)
    {
        var differenceCount = 0;
        foreach (var file in GeneratedFileSet.Create(repositoryDirectory))
        {
            var path = Path.Combine(repositoryDirectory, file.Path);
            if (File.Exists(path) && File.ReadAllText(path) == file.Text)
            {
                continue;
            }

            differenceCount++;
            if (checksOnly)
            {
                _output.WriteLine($"{file.Path} does not match its definition");
                continue;
            }

            var directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory!);
            File.WriteAllText(path, file.Text);
            _output.WriteLine($"{file.Path} updated");
        }

        return checksOnly && differenceCount > 0
            ? ExitCode.OutOfDate
            : ExitCode.Success;
    }
}
