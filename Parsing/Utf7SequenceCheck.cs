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
using System.Buffers;

namespace HyperText.Parsing;

// Scores UTF-7, which has Base64 text after every plus sign.
internal sealed class Utf7SequenceCheck
{
    // After that many plus signs, at least one sequence must have been valid.
    private const int MaximumStartCount = 8;
    private const int MissingSequencePenalty = 8 * EncodingScores.PairPenalty;

    // Eight Base64 characters are three UTF-16 units. A sequence can also end after one or two units, and then the last
    // character has unused bits, which must be zero.
    private const int CharactersPerGroup = 8;
    private const int OneUnitLength = 3;
    private const int TwoUnitLength = 6;
    private const int OneUnitUnusedBits = 0b11;
    private const int TwoUnitUnusedBits = 0b1111;

    private static readonly SearchValues<byte> Base64Characters = SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"u8);

    private int _startCount;
    private int _validEnd;

    public void CheckPair(ReadOnlySpan<byte> text, BytePair pair, EncodingScores scores)
    {
        // A plus sign inside of a valid sequence is not a start.
        if (pair.Offset < _validEnd)
        {
            return;
        }

        _startCount++;

        // An escaped plus sign says nothing.
        if (pair.Second is (byte)'-')
        {
            return;
        }

        // The second byte of the last pair is not part of the text.
        var rest = text[(pair.Offset + 1)..];
        var length = Base64Characters.Contains(pair.Second)
            ? GetSequenceLength(rest)
            : 0;

        // Correct, but too short to be sure.
        if (length is OneUnitLength or TwoUnitLength)
        {
            return;
        }

        if (IsValid(rest[..length]))
        {
            scores.Raise(EncodingCandidate.Utf7, EncodingScores.PairBonus);
            _validEnd = pair.Offset + length + 1;
        }
        else
        {
            scores.Lower(EncodingCandidate.Utf7, EncodingScores.PairPenalty);
        }
    }

    public void CheckStartCount(EncodingScores scores)
    {
        if (_startCount >= MaximumStartCount && _validEnd == 0)
        {
            scores.Lower(EncodingCandidate.Utf7, MissingSequencePenalty);
        }
    }

    private static int GetSequenceLength(ReadOnlySpan<byte> text)
    {
        // This is a line that somebody drew with plus signs.
        if (text.Length > 3 && text.StartsWith("+++"u8))
        {
            return 1;
        }

        var length = text.IndexOfAnyExcept(Base64Characters);

        // At the end of the text, Chromium leaves out the last character.
        return length < 0
            ? text.Length - 1
            : length;
    }

    // Ordinary words are Base64 text as well, but they lack the mixture of characters.
    private static bool IsValid(ReadOnlySpan<byte> sequence)
    {
        var remainder = sequence.Length % CharactersPerGroup;
        if (remainder is not (0 or OneUnitLength or TwoUnitLength))
        {
            return false;
        }

        // Chromium counts only the digit zero, which is the most frequent one in Latin text.
        var plusCount = sequence.Count((byte)'+');
        var zeroCount = sequence.Count((byte)'0');
        var lowercaseCount = 0;
        var uppercaseCount = 0;
        foreach (var character in sequence)
        {
            if (char.IsAsciiLetterLower((char)character))
            {
                lowercaseCount++;
            }
            else if (char.IsAsciiLetterUpper((char)character))
            {
                uppercaseCount++;
            }
        }

        var letterMinimum = 1 + sequence.Length / 16;
        var digitMinimum = 1 + sequence.Length / 32;
        if (plusCount > letterMinimum || lowercaseCount < letterMinimum || uppercaseCount < letterMinimum || zeroCount < digitMinimum)
        {
            return false;
        }

        var lastValue = GetBase64Value(sequence[^1]);
        return remainder switch
        {
            OneUnitLength => (lastValue & OneUnitUnusedBits) == 0,
            TwoUnitLength => (lastValue & TwoUnitUnusedBits) == 0,
            _ => true,
        };
    }

    private static int GetBase64Value(byte character)
    {
        return character switch
        {
            >= (byte)'A' and <= (byte)'Z' => character - 'A',
            >= (byte)'a' and <= (byte)'z' => character - 'a' + 26,
            >= (byte)'0' and <= (byte)'9' => character - '0' + 52,
            (byte)'+' => 62,
            _ => 63,
        };
    }
}
