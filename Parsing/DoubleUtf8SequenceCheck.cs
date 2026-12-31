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

// Scores text that was converted from windows-1252 to UTF-8 twice. The first conversion turns a
// letter into two or three bytes, and the second one into characters that start with a few typical
// bytes: C2, C3, C5, C6, CB and E2.
internal sealed class DoubleUtf8SequenceCheck
{
    private const int StateSize = 16;
    private const int FirstCharacterEvent = 2;
    private const int LastCharacterEvent = 4;
    private const int EventCount = 5;
    private const int CharactersPerSequence = 2;

    private readonly int[] _eventCounts = new int[EventCount];
    private int _state;

    // A character of three bytes shifts the next pairs by one byte.
    private int _shift;

    // The next state by the current one and the class of a pair. The classes are four each for:
    // other pairs, E2 with 8x to Bx, a typical start of two bytes with 8x to Bx, and C3 with 8x to
    // Bx. The states are:
    // 0: start of a sequence
    // 1: after an error
    // 2: after C3 8x or C3 9x
    // 3: after C3 Ax
    // 4: after C3 Ax E2 xx
    // 5, 6, 7: three, two and one more C2 xx needed after C3 Bx
    private static ReadOnlySpan<byte> States =>
    [
        0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 3, 5,
        0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 3, 5,
        1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 4, 4, 4, 4, 7, 7, 7, 7, 1, 1, 1, 1,
        4, 4, 4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 6, 6, 6, 6, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 7, 7, 7, 7, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1,
    ];

    // What happens at the same time: 0 for nothing, 1 for an error, and more for a complete
    // sequence.
    private static ReadOnlySpan<byte> Events =>
    [
        0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0,
        0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0,
        1, 1, 1, 1, 3, 3, 3, 3, 2, 2, 2, 2, 1, 1, 1, 1,
        1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 4, 4, 4, 4, 4, 4, 4, 4, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 3, 3, 3, 3, 1, 1, 1, 1,
    ];

    // Whether the shift changes: after C3 and in the middle of a sequence, for the classes of E2.
    private static ReadOnlySpan<byte> ShiftChanges =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    ];

    // False in the middle of a sequence.
    public bool IsComplete => _state == 0;

    public bool HasSequences { get; private set; }

    public void Run(BytePairList pairs, EncodingScores scores, int weightShift)
    {
        // Only pairs that are not skipped advance this index. Chromium does the same.
        var checkedIndex = pairs.ScoredCount;
        for (var i = pairs.ScoredCount; i < pairs.Count; i++)
        {
            var state = _state;
            if (!pairs.IsConsecutive(checkedIndex))
            {
                _shift = 0;
                var spaceIndex = state * StateSize + GetPairClass((byte)' ', (byte)' ');
                _eventCounts[Events[spaceIndex]]++;
                state = States[spaceIndex];
            }

            if (_shift > 0 && i == pairs.Count - 1)
            {
                continue;
            }

            var pairClass = _shift == 0
                ? GetPairClass(pairs[i].First, pairs[i].Second)
                : GetPairClass(pairs[i].Second, pairs[i + 1].First);
            var index = state * StateSize + pairClass;
            _shift ^= ShiftChanges[index];
            _eventCounts[Events[index]]++;
            _state = States[index];
            checkedIndex++;
        }

        // Errors have an effect on UTF-8 already.
        var sequenceCount = 0;
        for (var i = FirstCharacterEvent; i <= LastCharacterEvent; i++)
        {
            sequenceCount += _eventCounts[i];
        }

        HasSequences |= sequenceCount > 0;
        scores.Raise(EncodingCandidate.DoubleUtf8, (CharactersPerSequence * sequenceCount * EncodingScores.SequenceBonus) >> weightShift);
        _eventCounts.AsSpan().Clear();
    }

    private static int GetPairClass(byte first, byte second)
    {
        var range = (second >> 4) & 0x03;
        return first switch
        {
            0xE2 => 4 + range,
            0xC2 or 0xC5 or 0xC6 or 0xCB => 8 + range,
            0xC3 => 12 + range,
            _ => range,
        };
    }
}
