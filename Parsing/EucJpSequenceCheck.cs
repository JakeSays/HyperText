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

namespace HyperText.Parsing;

// Helps EUC-JP after a character of three bytes. The next pairs then consist of the second byte of one character and the
// first byte of another, and have low scores.
internal sealed class EucJpSequenceCheck
{
    // The first byte of a character of three bytes.
    private const byte LongCharacterStart = 0x8F;

    private const int ShiftedPairBonus = 2 * EncodingScores.GentlePairBonus;

    private bool _isShifted;

    public void Run(BytePairList pairs, EncodingScores scores)
    {
        foreach (var pair in pairs.New)
        {
            if (_isShifted)
            {
                scores.Raise(EncodingCandidate.EucJp, ShiftedPairBonus);
            }

            Advance(pair.First);
            Advance(pair.Second);
        }
    }

    private void Advance(byte value)
    {
        _isShifted = value switch
        {
            < 0x80 => false,
            LongCharacterStart => !_isShifted,
            _ => _isShifted,
        };
    }
}
