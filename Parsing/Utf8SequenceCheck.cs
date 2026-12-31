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

namespace HyperText.Parsing;

// Scores UTF-8 by its valid and invalid sequences of bytes.
internal sealed class Utf8SequenceCheck
{
    private const int StateSize = 16;
    private const int ErrorEvent = 1;
    private const int FirstCharacterEvent = 2;
    private const int LastCharacterEvent = 4;
    private const int EventCount = 5;

    // An error costs as much as two bytes.
    private const int BytesPerError = 2;
    private const int BytesPerMisleadingPair = 3;

    private readonly int[] _eventCounts = new int[EventCount];
    private int _state;

    // The next state by the current one and the upper half of a byte. The states are:
    // 0: start of a character
    // 1: last byte of two
    // 2, 3: second and last byte of three
    // 4, 5, 6: second, third and last byte of four
    // 7: after an error. Only an ASCII character ends it, because the middle of GB text can look
    // like valid UTF-8.
    private static ReadOnlySpan<byte> States =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7, 1, 1, 2, 4,
        0, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7,
        0, 7, 0, 0, 0, 0, 0, 0, 3, 3, 3, 3, 7, 7, 7, 7,
        0, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7,
        0, 7, 0, 0, 0, 0, 0, 0, 5, 5, 5, 5, 7, 7, 7, 7,
        0, 7, 0, 0, 0, 0, 0, 0, 6, 6, 6, 6, 7, 7, 7, 7,
        0, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7,
        0, 7, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7, 7, 7, 7, 7,
    ];

    // What happens at the same time: 0 for nothing, 1 for an error, and the length of a complete
    // character.
    private static ReadOnlySpan<byte> Events =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 3, 3, 3, 3, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 4, 4, 4, 4, 1, 1, 1, 1,
        0, 1, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1,
    ];

    // False in the middle of a character.
    public bool IsComplete => _state == 0;

    public bool HasCharacters { get; private set; }

    public void Run(BytePairList pairs, EncodingScores scores, int weightShift)
    {
        var misleadingPairCount = 0;
        for (var i = pairs.ScoredCount; i < pairs.Count; i++)
        {
            var pair = pairs[i];
            if (IsMisleading(pair))
            {
                misleadingPairCount++;
            }

            if (!pairs.IsConsecutive(i))
            {
                Advance((byte)' ');
            }

            Advance(pair.First);
            Advance(pair.Second);
        }

        scores.Raise(EncodingCandidate.Iso88591, EncodingScores.SequenceBonus * misleadingPairCount);
        scores.Raise(EncodingCandidate.Windows1252, EncodingScores.SequenceBonus * misleadingPairCount);

        var byteCount = -BytesPerMisleadingPair * misleadingPairCount;
        for (var length = FirstCharacterEvent; length <= LastCharacterEvent; length++)
        {
            byteCount += length * _eventCounts[length];
            HasCharacters |= _eventCounts[length] > 0;
        }

        var bonus = (byteCount * EncodingScores.SequenceBonus) >> weightShift;
        var penalty = (BytesPerError * _eventCounts[ErrorEvent] * EncodingScores.GentlePairPenalty) >> weightShift;
        scores.Raise(EncodingCandidate.Utf8, bonus - penalty);
        scores.Raise(EncodingCandidate.DoubleUtf8, bonus - penalty);
        _eventCounts.AsSpan().Clear();
    }

    // These are valid characters, but in fact they are the ends of windows-1252 words, such as a
    // sharp s with a quotation mark.
    private static bool IsMisleading(BytePair pair)
    {
        return pair.First switch
        {
            0xC9 => pair.Second is 0xAE,
            0xDF => pair.Second is 0x92 or 0x93 or 0xAB,
            _ => false,
        };
    }

    private void Advance(byte value)
    {
        var index = _state * StateSize + (value >> 4);
        _eventCounts[Events[index]]++;
        _state = States[index];
    }
}
