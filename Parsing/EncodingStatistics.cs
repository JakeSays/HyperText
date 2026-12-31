// Copyright 2016 Google Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HyperText.Parsing;

// The statistics of the detector, which come from millions of pages. They are a text resource that
// is loaded when the first message needs them.
internal sealed class EncodingStatistics
{
    private const string ResourceName = "PairScores.txt";
    private const int ByteCount = 256;

    // The bytes of the precise tables are in lines of 256.
    private const int PreciseTableCount = 22;
    private const int LinesPerPreciseTable = 4;
    private const int PreciseTablesPerCandidate = 4;
    private const byte MissingTable = 0xFF;

    private const int LetterClassCount = 32;
    private const int DigitsPerLetterClass = 16;
    private const int BitsPerLanguageGroup = 2;
    private const int LanguageGroupMask = (1 << BitsPerLanguageGroup) - 1;

    // The numbers from 1 to 26 are for ASCII letters.
    private const int PunctuationClass = 0;
    private const int AccentedAClass = 27;
    private const int AccentedEClass = 28;
    private const int AccentedIClass = 29;
    private const int AccentedOOrUClass = 30;
    private const int AccentedConsonantClass = 31;

    private static readonly Lazy<EncodingStatistics> LazyInstance = new(Load);

    private readonly byte[] _initialScores;
    private readonly PairScoreTable[] _pairScores;
    private readonly byte[][] _likelyCandidates;

    // For each combination of two letters, two bits for every third letter.
    private readonly ulong[][] _languageGroups;

    public static EncodingStatistics Instance => LazyInstance.Value;

    private EncodingStatistics(byte[] initialScores, PairScoreTable[] pairScores, byte[][] likelyCandidates, ulong[][] languageGroups)
    {
        _initialScores = initialScores;
        _pairScores = pairScores;
        _likelyCandidates = likelyCandidates;
        _languageGroups = languageGroups;
    }

    // How frequent an encoding is in general.
    public int GetInitialScore(EncodingCandidate candidate)
    {
        return _initialScores[(int)candidate];
    }

    public PairScoreTable GetPairScores(EncodingCandidate candidate)
    {
        return _pairScores[(int)candidate];
    }

    // The encoding in which most of the occurrences of a pair are.
    public EncodingCandidate GetLikelyCandidate(byte first, byte second)
    {
        return (EncodingCandidate)_likelyCandidates[first][second];
    }

    public LatinLanguageGroup GetLanguageGroup(ReadOnlySpan<byte> letters)
    {
        var bits = _languageGroups[GetLetterClass(letters[0])][GetLetterClass(letters[1])];
        var shift = GetLetterClass(letters[2]) * BitsPerLanguageGroup;
        return (LatinLanguageGroup)((int)(bits >> shift) & LanguageGroupMask);
    }

    // Reduces a byte to five bits, for all encodings with Latin letters at once.
    private static int GetLetterClass(byte letter)
    {
        return letter switch
        {
            >= (byte)'a' and <= (byte)'z' => letter - 'a' + 1,
            >= (byte)'A' and <= (byte)'Z' => letter - 'A' + 1,
            < 0x80 => PunctuationClass,
            < 0xC0 => GetSymbolClass(letter & 0x0F),
            _ => GetAccentedClass(letter & 0x1F),
        };
    }

    // Some encodings have a few letters between the symbols.
    private static int GetSymbolClass(int position)
    {
        return position switch
        {
            0x01 => AccentedAClass,
            0x08 => AccentedOOrUClass,
            _ => AccentedConsonantClass,
        };
    }

    // Uppercase and lowercase letters have the same position.
    private static int GetAccentedClass(int position)
    {
        return position switch
        {
            >= 0x01 and <= 0x04 => AccentedAClass,
            >= 0x09 and <= 0x0B => AccentedEClass,
            >= 0x0C and <= 0x0E => AccentedIClass,
            >= 0x13 and <= 0x16 => AccentedOOrUClass,
            >= 0x19 and <= 0x1C => AccentedOOrUClass,
            _ => AccentedConsonantClass,
        };
    }

    private static EncodingStatistics Load()
    {
        var lines = new Queue<string>(EncodingIndex.ReadLines(ResourceName));
        var initialScores = Convert.FromHexString(lines.Dequeue());

        // The precise tables come after the lines that refer to them.
        var candidateLines = DequeueMany(lines, EncodingCandidateInfo.Count * CandidateLines.Count);
        var preciseLines = DequeueMany(lines, PreciseTableCount * LinesPerPreciseTable);
        byte[][] preciseTables = [.. preciseLines.Chunk(LinesPerPreciseTable).Select(chunk => Convert.FromHexString(string.Concat(chunk)))];
        PairScoreTable[] pairScores = [.. candidateLines.Chunk(CandidateLines.Count).Select(chunk => CreatePairScores(chunk, preciseTables))];

        byte[][] likelyCandidates = [.. DequeueMany(lines, ByteCount).Select(Convert.FromHexString)];
        ulong[][] languageGroups = [.. DequeueMany(lines, LetterClassCount).Select(ReadLanguageGroups)];
        return new EncodingStatistics(initialScores, pairScores, likelyCandidates, languageGroups);
    }

    private static List<string> DequeueMany(Queue<string> lines, int count)
    {
        var result = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            result.Add(lines.Dequeue());
        }

        return result;
    }

    private static PairScoreTable CreatePairScores(string[] lines, byte[][] preciseTables)
    {
        var head = Convert.FromHexString(lines[CandidateLines.Head]);
        var preciseScores = new byte[]?[PreciseTablesPerCandidate];
        for (var i = 0; i < PreciseTablesPerCandidate; i++)
        {
            var number = head[i + 1];
            preciseScores[i] = number == MissingTable
                ? null
                : preciseTables[number];
        }

        var firstScores = Convert.FromHexString(lines[CandidateLines.FirstScores]);
        var secondScores = Convert.FromHexString(lines[CandidateLines.SecondScores]);
        var crossScores = Convert.FromHexString(lines[CandidateLines.CrossScores]);
        return new PairScoreTable(head[0], preciseScores, firstScores, secondScores, crossScores);
    }

    private static ulong[] ReadLanguageGroups(string line)
    {
        var groups = new ulong[LetterClassCount];
        for (var i = 0; i < LetterClassCount; i++)
        {
            var digits = line.AsSpan(i * DigitsPerLetterClass, DigitsPerLetterClass);
            groups[i] = ulong.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }

        return groups;
    }

    // The positions of the lines for one candidate.
    private static class CandidateLines
    {
        public const int Head = 0;
        public const int FirstScores = 1;
        public const int SecondScores = 2;
        public const int CrossScores = 3;
        public const int Count = 4;
    }
}
