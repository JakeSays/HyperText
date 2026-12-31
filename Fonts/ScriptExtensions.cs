using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using HarfBuzzSharp;

namespace HyperText.Fonts;

// The characters that belong to several scripts, such as the punctuation marks of Chinese and
// Japanese.
internal sealed class ScriptExtensions
{
    private const string ResourceName = "ScriptExtensions.txt";
    private const char CommentMark = '#';
    private const int BasicPlaneSize = 0x10000;

    private static readonly Lazy<ScriptExtensions> LazyInstance = new(() => new ScriptExtensions());

    // The different lists of scripts. The first one is empty.
    private readonly ImmutableArray<ImmutableArray<Script>> _lists;

    // The number of the list for each character of the first plane, and for some characters of the
    // others
    private readonly byte[] _basicPlane = new byte[BasicPlaneSize];
    private readonly Dictionary<int, byte> _otherPlanes = [];

    public static ScriptExtensions Instance => LazyInstance.Value;

    private ScriptExtensions()
    {
        using var stream = typeof(ScriptExtensions).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        var lists = ImmutableArray.CreateBuilder<ImmutableArray<Script>>();
        lists.Add([]);
        var numbers = new Dictionary<string, byte>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            const int PartCount = 3;
            var parts = line.Split(' ', PartCount);
            if (!numbers.TryGetValue(parts[2], out var number))
            {
                number = checked((byte)lists.Count);
                numbers.Add(parts[2], number);
                lists.Add(ParseScripts(parts[2]));
            }

            var last = ParseCharacter(parts[1]);
            for (var i = ParseCharacter(parts[0]); i <= last; i++)
            {
                if (i < BasicPlaneSize)
                {
                    _basicPlane[i] = number;
                }
                else
                {
                    _otherPlanes.Add(i, number);
                }
            }
        }

        _lists = lists.DrainToImmutable();
    }

    // The most likely script is the first one. "Common" or "Inherited" precedes it if the character
    // fits all scripts. The result is empty if the character only has a single script.
    public ImmutableArray<Script> Find(int character)
    {
        var number = character < BasicPlaneSize
            ? _basicPlane[character]
            : _otherPlanes.GetValueOrDefault(character);
        return _lists[number];
    }

    private static int ParseCharacter(string text)
    {
        return int.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    private static ImmutableArray<Script> ParseScripts(string text)
    {
        var scripts = ImmutableArray.CreateBuilder<Script>();
        foreach (var name in text.Split(' '))
        {
            scripts.Add(Script.Parse(name));
        }

        return scripts.DrainToImmutable();
    }
}
