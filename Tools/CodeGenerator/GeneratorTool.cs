using System;
using System.Collections.Generic;
using System.IO;

namespace HyperText.CodeGenerator;

/// <summary>
/// Creates files from definitions, or compares them. Another repository can have a generator for
/// its own files, which uses this class.
/// </summary>
public sealed class GeneratorTool
{
    private const string CheckOption = "--check";

    private readonly TextWriter _output;
    private readonly TextWriter _errors;
    private readonly string _usage;
    private readonly Func<string, List<GeneratedOutput>> _createFiles;

    /// <summary>Creates the program.</summary>
    /// <param name="output">The target for the list of changed files.</param>
    /// <param name="errors">The target for problems and for the help text.</param>
    /// <param name="programName">The name of the program in the help text.</param>
    /// <param name="definitionDirectory">The place of the definitions in the help text.</param>
    /// <param name="createFiles">
    /// Creates all files. The argument is the directory of the repository.
    /// </param>
    public GeneratorTool(TextWriter output, TextWriter errors, string programName, string definitionDirectory, Func<string, List<GeneratedOutput>> createFiles)
    {
        _output = output;
        _errors = errors;
        _createFiles = createFiles;
        _usage = $"""
            Usage: {programName} [{CheckOption}] <repository directory>

            Creates the generated files from the definitions in {definitionDirectory}.

            {CheckOption}  Change nothing, and report the files that do not match their definitions.
            """;
    }

    /// <summary>Creates the files that are out of date, or only reports them.</summary>
    /// <param name="arguments">The arguments of the program.</param>
    /// <returns>The result for the operating system.</returns>
    public ExitCode Run(string[] arguments)
    {
        switch (arguments)
        {
            case [CheckOption, var directory]:
                return Process(directory, true);
            case [var directory] when directory is not CheckOption:
                return Process(directory, false);
            default:
                _errors.WriteLine(_usage);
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
        foreach (var file in _createFiles(repositoryDirectory))
        {
            var path = Path.Combine(repositoryDirectory, file.Path);
            if (File.Exists(path) && file.Matches(File.ReadAllBytes(path)))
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
            File.WriteAllBytes(path, file.CreateContent());
            _output.WriteLine($"{file.Path} updated");
        }

        return checksOnly && differenceCount > 0
            ? ExitCode.OutOfDate
            : ExitCode.Success;
    }
}
