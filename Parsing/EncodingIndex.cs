using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HyperText.Parsing;

// One of the large tables of the Encoding Standard, for encodings with several bytes per character.
// The tables are text resources that contain the characters themselves. Each one is loaded when the
// first message needs it.
internal sealed class EncodingIndex
{
    private const char CommentStart = '#';

    private static readonly Lazy<EncodingIndex> LazyBig5 = new(() => Load("Big5.txt"));
    private static readonly Lazy<EncodingIndex> LazyEucKr = new(() => Load("EucKr.txt"));
    private static readonly Lazy<EncodingIndex> LazyGb18030 = new(() => Load("Gb18030.txt"));
    private static readonly Lazy<EncodingIndex> LazyJis0208 = new(() => Load("Jis0208.txt"));
    private static readonly Lazy<EncodingIndex> LazyJis0212 = new(() => Load("Jis0212.txt"));

    private readonly Rune[] _characters;

    public static EncodingIndex Big5 => LazyBig5.Value;

    public static EncodingIndex EucKr => LazyEucKr.Value;

    public static EncodingIndex Gb18030 => LazyGb18030.Value;

    public static EncodingIndex Jis0208 => LazyJis0208.Value;

    public static EncodingIndex Jis0212 => LazyJis0212.Value;

    public int Count => _characters.Length;

    private EncodingIndex(Rune[] characters)
    {
        _characters = characters;
    }

    // The result is false for a position that lacks a character.
    public bool Find(int position, out Rune character)
    {
        character = Rune.ReplacementChar;
        if (position < 0 || position >= _characters.Length)
        {
            return false;
        }

        character = _characters[position];
        return character != Rune.ReplacementChar;
    }

    public static List<string> ReadLines(string resourceName)
    {
        using var stream = typeof(EncodingIndex).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The resource {resourceName} is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var lines = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            if (line is not ("" or [CommentStart, ..]))
            {
                lines.Add(line);
            }
        }

        return lines;
    }

    private static EncodingIndex Load(string resourceName)
    {
        var characters = new List<Rune>();
        foreach (var line in ReadLines(resourceName))
        {
            foreach (var character in line.EnumerateRunes())
            {
                characters.Add(character);
            }
        }

        return new EncodingIndex([.. characters]);
    }
}
