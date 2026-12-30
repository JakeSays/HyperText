using System;
using System.Collections.Generic;
using System.IO;

namespace HyperText.CodeGenerator;

// One line of a definition file. Empty lines and comment lines, which start with #, are left out.
internal sealed class DefinitionLine
{
    private const char CommentStart = '#';
    private const char FieldSeparator = '|';

    private readonly string _path;
    private readonly int _number;

    public string Text { get; }

    private DefinitionLine(string path, int number, string text)
    {
        _path = path;
        _number = number;
        Text = text;
    }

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

    // For a problem that does not belong to a single line.
    public static InvalidDataException CreateFileException(string path, string problem)
    {
        return new InvalidDataException($"{path}: {problem}");
    }

    // For files whose lines consist of several fields with a separator.
    public string[] SplitFields(int count)
    {
        var fields = Text.Split(FieldSeparator, StringSplitOptions.TrimEntries);
        return fields.Length == count
            ? fields
            : throw CreateException($"A line needs {count} fields");
    }

    public InvalidDataException CreateException(string problem)
    {
        return new InvalidDataException($"{_path}:{_number}: {problem}");
    }
}
