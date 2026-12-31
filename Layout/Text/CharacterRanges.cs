using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace HyperText.Layout.Text;

// A set of characters from a resource. Each line of the resource is the first and the last
// character of a range.
internal sealed class CharacterRanges
{
    private const char CommentMark = '#';

    private readonly int[] _starts;
    private readonly int[] _ends;

    private CharacterRanges(int[] starts, int[] ends)
    {
        _starts = starts;
        _ends = ends;
    }

    public static CharacterRanges Load(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The resource '{resourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        var starts = new List<int>();
        var ends = new List<int>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            var separator = line.IndexOf(' ');
            starts.Add(int.Parse(line.AsSpan(0, separator), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
            ends.Add(int.Parse(line.AsSpan(separator + 1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
        }

        return new CharacterRanges([.. starts], [.. ends]);
    }

    public bool Contains(int character)
    {
        var index = Array.BinarySearch(_starts, character);
        if (index >= 0)
        {
            return true;
        }

        // The complement is the position of the next range.
        var previous = ~index - 1;
        return previous >= 0 && character <= _ends[previous];
    }
}
