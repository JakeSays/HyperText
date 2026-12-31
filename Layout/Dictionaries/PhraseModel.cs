// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HyperText.Layout.Dictionaries;

// Estimates whether a Japanese phrase ends between two characters. Each of the characters around
// the place has a weight, and so do pairs and groups of three. The weights result from machine
// learning: https://github.com/google/budoux
internal sealed class PhraseModel
{
    // The characters that matter: three before the place, and three after it
    public const int WindowLength = 6;
    public const int LengthBefore = 3;

    private const string ResourceName = "JapanesePhrases.txt";
    private const char CommentMark = '#';
    private const int MaximumGroupLength = 3;
    private const int MaximumCharacterLength = 2;

    // The names of the features with one, two and three characters
    private static readonly string[][] Features =
    [
        ["UW1", "UW2", "UW3", "UW4", "UW5", "UW6"],
        ["BW1", "BW2", "BW3"],
        ["TW1", "TW2", "TW3", "TW4"],
    ];

    // The index of the first character for the first feature of each length
    private static readonly int[] FirstCharacters = [0, 1, 0];

    private static readonly Lazy<PhraseModel> LazyInstance = new(() => new PhraseModel());

    private readonly Dictionary<string, Dictionary<string, int>> _weights = [];

    // The estimate for a place that lacks all known features
    private readonly int _base;

    public static PhraseModel Instance => LazyInstance.Value;

    private PhraseModel()
    {
        foreach (var names in Features)
        {
            foreach (var name in names)
            {
                _weights.Add(name, []);
            }
        }

        using var stream = typeof(PhraseModel).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        var sum = 0;
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            var parts = line.Split(' ');
            var weight = int.Parse(parts[2], CultureInfo.InvariantCulture);
            _weights[parts[0]][parts[1]] = weight;
            sum += weight;
        }

        _base = -sum / 2;
    }

    // Whether a phrase ends in the middle of the window. A character before the start of the text
    // or after its end is null.
    public bool IsPhraseEnd(ReadOnlySpan<Rune?> window)
    {
        var estimate = _base;
        for (var length = 1; length <= MaximumGroupLength; length++)
        {
            var names = Features[length - 1];
            for (var i = 0; i < names.Length; i++)
            {
                estimate += FindWeight(names[i], window.Slice(FirstCharacters[length - 1] + i, length));
            }
        }

        return estimate > 0;
    }

    private int FindWeight(string feature, ReadOnlySpan<Rune?> characters)
    {
        Span<char> text = stackalloc char[MaximumGroupLength * MaximumCharacterLength];
        var length = 0;
        foreach (var character in characters)
        {
            if (character is not { } rune)
            {
                return 0;
            }

            length += rune.EncodeToUtf16(text[length..]);
        }

        var weights = _weights[feature].GetAlternateLookup<ReadOnlySpan<char>>();
        return weights.TryGetValue(text[..length], out var weight)
            ? weight
            : 0;
    }
}
