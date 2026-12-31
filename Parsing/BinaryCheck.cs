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

using System.Numerics;

namespace HyperText.Parsing;

// Scores data that is not text by how many different kinds of pairs it contains, and by how dense
// they are. The density also matters for UTF-16 and UTF-32.
internal sealed class BinaryCheck
{
    private const int QuadrantCount = 4;
    private const int QuadrantBonus = 2 * EncodingScores.PairBonus;

    // The kinds of pairs are a grid of 8 by 4.
    private const int MinimumKindCount = 11;
    private const int KindBonus = 4 * EncodingScores.PairBonus;

    // Data that starts with that much ASCII text is not binary.
    private const int MaximumAsciiStart = 6 * 1_024;
    private const int MaximumCheckedLength = 8 * 1_024;

    private const int BytesPerPair = 2;
    private const int SparseRatio = 16;
    private const int DenseRatio = 4;
    private const int MinimumPairCount = 8;
    private const int MinimumQuadrantCount = 2;
    private const int SparsePenalty = 4 * EncodingScores.PairPenalty;

    // One bit for each quadrant and each kind that has occurred.
    private uint _quadrants;
    private uint _kinds;

    // Returns false if a pair of this kind has occurred before. Such pairs can be markers between
    // texts.
    public bool AddKind(BytePair pair)
    {
        var bit = GetKindBit(pair);
        var isNew = (_kinds & bit) == 0;
        _kinds |= bit;
        return isNew;
    }

    public void CheckPair(BytePair pair, EncodingScores scores)
    {
        var quadrant = ((pair.First & 0x80) >> 6) | ((pair.Second & 0x80) >> 7);
        var quadrantBit = 1u << quadrant;
        if ((_quadrants & quadrantBit) == 0)
        {
            _quadrants |= quadrantBit;
            if (BitOperations.PopCount(_quadrants) == QuadrantCount)
            {
                scores.Raise(EncodingCandidate.Binary, QuadrantBonus);
            }
        }

        if (AddKind(pair) && BitOperations.PopCount(_kinds) >= MinimumKindCount)
        {
            scores.Raise(EncodingCandidate.Binary, KindBonus);
        }
    }

    // The position is the end of the text that the pairs are from.
    public void CheckDensity(BytePairList pairs, int position, EncodingScores scores)
    {
        var start = pairs[0].Offset;
        if (start >= MaximumAsciiStart || position >= MaximumCheckedLength)
        {
            Lower(scores);
            return;
        }

        var length = position - start;
        if (pairs.Count * BytesPerPair * SparseRatio < length)
        {
            Lower(scores);
        }

        var isDense = pairs.Count * BytesPerPair * DenseRatio >= length;
        if (pairs.Count >= MinimumPairCount && isDense && BitOperations.PopCount(_quadrants) >= MinimumQuadrantCount)
        {
            scores.Raise(EncodingCandidate.Binary, EncodingScores.FamilyDistance);
            scores.RaiseUtf16And32(EncodingScores.FamilyDistance);
        }
    }

    public void RunFinal(EncodingScores scores)
    {
        var missingCount = QuadrantCount - BitOperations.PopCount(_quadrants);
        var penalty = missingCount switch
        {
            0 => 0,
            1 => 2 * EncodingScores.PairPenalty,
            _ => 4 * EncodingScores.PairPenalty,
        };
        scores.Lower(EncodingCandidate.Binary, penalty);
    }

    private static void Lower(EncodingScores scores)
    {
        scores.Lower(EncodingCandidate.Binary, SparsePenalty);
        scores.LowerUtf16And32(SparsePenalty);
    }

    private static uint GetKindBit(BytePair pair)
    {
        var kind = ((pair.First & 0xE0) >> 3) | ((pair.Second & 0xC0) >> 6);
        return 1u << kind;
    }
}
