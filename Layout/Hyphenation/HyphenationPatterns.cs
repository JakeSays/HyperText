// Copyright 2015 The Android Open Source Project
// Licensed under the Apache License, Version 2.0. See http://www.apache.org/licenses/LICENSE-2.0.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Runtime.InteropServices;

namespace HyperText.Layout.Hyphenation;

// The hyphenation patterns of a language, for Liang's algorithm. Each pattern is a part of a word
// with numbers between its letters. The largest number for a place in a word counts, and an odd one
// allows a break there. The files have the format of Android.
internal sealed class HyphenationPatterns
{
    // No break is closer to the ends of a word.
    private const int MinimumPrefix = 2;
    private const int MinimumSuffix = 3;

    // Longer words only break at soft hyphens.
    private const int MaximumLength = 62;

    private const char SoftHyphen = '\u00AD';

    // The positions in the header, as numbers with 32 bits
    private const int AlphabetIndex = 2;
    private const int TrieIndex = 3;
    private const int PatternIndex = 4;

    // An alphabet starts with its kind. The first kind is an array of bytes for a range of
    // characters, and the second one is a sorted list.
    private const uint ArrayAlphabet = 0;
    private const int ArrayAlphabetHeaderSize = 3;
    private const int ListAlphabetHeaderSize = 2;
    private const int ListCodeBits = 11;
    private const uint ListCodeMask = (1 << ListCodeBits) - 1;

    private const int TrieHeaderSize = 6;
    private const int PatternHeaderSize = 4;
    private const int PatternLengthShift = 26;
    private const int PatternDistanceShift = 20;
    private const uint PatternDistanceMask = 0x3F;
    private const uint PatternPositionMask = 0xFFFFF;

    private readonly byte[] _file;
    private readonly int _alphabet;
    private readonly int _trie;
    private readonly int _patterns;

    private ReadOnlySpan<uint> Numbers => MemoryMarshal.Cast<byte, uint>(_file);

    // The language, in lower case
    public string Language { get; }

    private HyphenationPatterns(string language, byte[] file)
    {
        Language = language;
        _file = file;
        var numbers = Numbers;
        _alphabet = (int)numbers[AlphabetIndex] / sizeof(uint);
        _trie = (int)numbers[TrieIndex] / sizeof(uint);
        _patterns = (int)numbers[PatternIndex] / sizeof(uint);
    }

    // The files are resources of this assembly.
    public static HyphenationPatterns Load(string language, string resourceName)
    {
        using var stream = typeof(HyphenationPatterns).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The resource '{resourceName}' does not exist.");

        // The size of the last file is not a multiple of four, but all numbers are at such
        // positions.
        var file = new byte[stream.Length];
        stream.ReadExactly(file);
        return new HyphenationPatterns(language, file);
    }

    // Marks each place in the word where it can break. The marks need to have the length of the
    // word.
    public void FindBreaks(ReadOnlySpan<char> word, Span<bool> breaks)
    {
        breaks.Clear();
        if (word.Length is >= MinimumPrefix + MinimumSuffix and <= MaximumLength)
        {
            // The ends of the word also have a code, because many patterns only match there.
            Span<ushort> codes = stackalloc ushort[word.Length + 2];
            if (FindCodes(word, codes))
            {
                ApplyPatterns(codes, breaks);
                return;
            }
        }

        for (var i = 1; i < word.Length; i++)
        {
            breaks[i] = word[i - 1] == SoftHyphen;
        }
    }

    // Returns false if a character does not belong to the language.
    private bool FindCodes(ReadOnlySpan<char> word, Span<ushort> codes)
    {
        codes[0] = 0;
        codes[^1] = 0;
        var alphabet = Numbers[_alphabet..];
        if (alphabet[0] == ArrayAlphabet)
        {
            var minimum = alphabet[1];
            var maximum = alphabet[2];
            var letters = _file.AsSpan((_alphabet + ArrayAlphabetHeaderSize) * sizeof(uint));
            for (var i = 0; i < word.Length; i++)
            {
                if (word[i] < minimum || word[i] >= maximum || letters[(int)(word[i] - minimum)] is 0)
                {
                    return false;
                }

                codes[i + 1] = letters[(int)(word[i] - minimum)];
            }

            return true;
        }

        var entries = alphabet.Slice(ListAlphabetHeaderSize, (int)alphabet[1]);
        for (var i = 0; i < word.Length; i++)
        {
            var index = entries.BinarySearch((uint)word[i] << ListCodeBits);
            if (index < 0)
            {
                index = ~index;
            }

            if (index == entries.Length || entries[index] >> ListCodeBits != word[i])
            {
                return false;
            }

            codes[i + 1] = (ushort)(entries[index] & ListCodeMask);
        }

        return true;
    }

    private void ApplyPatterns(ReadOnlySpan<ushort> codes, Span<bool> breaks)
    {
        var numbers = Numbers;
        var header = numbers.Slice(_trie, TrieHeaderSize);
        var characterMask = header[1];
        var linkShift = (int)header[2];
        var linkMask = header[3];
        var patternShift = (int)header[4];
        var nodes = numbers.Slice(_trie + TrieHeaderSize, (int)header[5]);
        var patternHeader = numbers.Slice(_patterns, PatternHeaderSize);
        var patterns = numbers.Slice(_patterns + PatternHeaderSize, (int)patternHeader[1]);
        var values = _file.AsSpan((_patterns * sizeof(uint)) + (int)patternHeader[2]);
        var end = codes.Length - MinimumSuffix - 1;
        Span<byte> result = stackalloc byte[breaks.Length];
        result.Clear();
        for (var start = 0; start < codes.Length - 1; start++)
        {
            var node = 0;
            for (var i = start; i < codes.Length; i++)
            {
                var entry = nodes[node + codes[i]];
                if ((entry & characterMask) != codes[i])
                {
                    break;
                }

                node = (int)((entry & linkMask) >> linkShift);
                var patternIndex = (int)(nodes[node] >> patternShift);
                if (patternIndex == 0)
                {
                    continue;
                }

                // Zeros at the end of a pattern are not in the file.
                var pattern = patterns[patternIndex];
                var length = (int)(pattern >> PatternLengthShift);
                var distance = (int)((pattern >> PatternDistanceShift) & PatternDistanceMask);
                var patternValues = values.Slice((int)(pattern & PatternPositionMask), length);
                var offset = i + 1 - (length + distance);
                for (var k = Math.Max(MinimumPrefix - offset, 0); k < Math.Min(length, end - offset); k++)
                {
                    result[offset + k] = Math.Max(result[offset + k], patternValues[k]);
                }
            }
        }

        for (var i = MinimumPrefix; i < end; i++)
        {
            breaks[i] = (result[i] & 1) != 0;
        }
    }
}
