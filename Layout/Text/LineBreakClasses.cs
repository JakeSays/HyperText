using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace HyperText.Layout.Text;

// Finds the line breaking class of a character. The table is only read when the first text needs
// it.
internal sealed class LineBreakClasses
{
    private const string ResourceName = "LineBreakClasses.txt";
    private const char CommentMark = '#';

    private static readonly Lazy<LineBreakClasses> LazyInstance = new(() => new LineBreakClasses());

    private readonly int[] _starts;
    private readonly int[] _ends;
    private readonly LineBreakClass[] _classes;

    private LineBreakClasses()
    {
        var starts = new List<int>();
        var ends = new List<int>();
        var classes = new List<LineBreakClass>();
        using var stream = typeof(LineBreakClasses).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            var parts = line.Split(' ');
            classes.Add(ParseClass(parts[0]));
            starts.Add(int.Parse(parts[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
            ends.Add(int.Parse(parts[2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
        }

        _starts = [.. starts];
        _ends = [.. ends];
        _classes = [.. classes];
    }

    public static LineBreakClass Find(int character)
    {
        var instance = LazyInstance.Value;
        var index = Array.BinarySearch(instance._starts, character);
        if (index < 0)
        {
            index = ~index - 1;
        }

        return index >= 0 && character <= instance._ends[index]
            ? instance._classes[index]
            : LineBreakClass.Other;
    }

    private static LineBreakClass ParseClass(string abbreviation)
    {
        return abbreviation switch
        {
            "AI" => LineBreakClass.Ambiguous,
            "AL" => LineBreakClass.Alphabetic,
            "BA" => LineBreakClass.BreakAfter,
            "CL" => LineBreakClass.ClosePunctuation,
            "CM" => LineBreakClass.CombiningMark,
            "CP" => LineBreakClass.CloseParenthesis,
            "EX" => LineBreakClass.Exclamation,
            "HL" => LineBreakClass.HebrewLetter,
            "HY" => LineBreakClass.Hyphen,
            "ID" => LineBreakClass.Ideographic,
            "IS" => LineBreakClass.InfixNumeric,
            "NU" => LineBreakClass.Numeric,
            "OP" => LineBreakClass.OpenPunctuation,
            "PO" => LineBreakClass.PostfixNumeric,
            "PR" => LineBreakClass.PrefixNumeric,
            "QU" => LineBreakClass.Quotation,
            "SA" => LineBreakClass.ComplexContext,
            "SY" => LineBreakClass.BreakSymbol,
            _ => throw new InvalidDataException($"The class '{abbreviation}' is not defined."),
        };
    }
}
