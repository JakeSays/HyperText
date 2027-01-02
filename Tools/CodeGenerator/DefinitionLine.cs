using System;
using System.Collections.Generic;
using System.IO;

namespace HyperText.CodeGenerator;

/// <summary>
/// One line of a definition file. Empty lines and comment lines, which start with #, are left out.
/// </summary>
public sealed class DefinitionLine
{
    private const char CommentStart = '#';
    private const char FieldSeparator = '|';

    private readonly string _path;
    private readonly int _number;

    /// <summary>The whole line.</summary>
    public string Text { get; }

    private DefinitionLine(string path, int number, string text)
    {
        _path = path;
        _number = number;
        Text = text;
    }

    /// <summary>Reads a definition file.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The lines with a definition.</returns>
    public static List<DefinitionLine> ReadAll(string path)
    {
        var lines = new List<DefinitionLine>();
        var number = 0;
        foreach (var text in File.ReadLines(path))
        {
            number++;
            if (text is "" or [CommentStart, ..])
            {
                continue;
            }

            var line = new DefinitionLine(path, number, text);
            lines.Add(line);
        }

        return lines;
    }

    /// <summary>Describes a problem that does not belong to a single line.</summary>
    /// <param name="path">The file.</param>
    /// <param name="problem">The problem.</param>
    /// <returns>The exception, which the caller throws.</returns>
    public static InvalidDataException CreateFileException(string path, string problem)
    {
        return new InvalidDataException($"{path}: {problem}");
    }

    /// <summary>Splits a line that consists of several fields with a vertical bar.</summary>
    /// <param name="count">The expected number of fields.</param>
    /// <returns>The trimmed fields.</returns>
    /// <exception cref="InvalidDataException">The line has another number of fields.</exception>
    public string[] SplitFields(int count)
    {
        var fields = Text.Split(FieldSeparator, StringSplitOptions.TrimEntries);
        return fields.Length == count
            ? fields
            : throw CreateException($"A line needs {count} fields");
    }

    /// <summary>Describes a problem in this line.</summary>
    /// <param name="problem">The problem.</param>
    /// <returns>The exception, which the caller throws.</returns>
    public InvalidDataException CreateException(string problem)
    {
        return new InvalidDataException($"{_path}:{_number}: {problem}");
    }
}
