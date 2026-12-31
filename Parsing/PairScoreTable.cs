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

// How likely every pair of bytes is in one encoding. A full table would have 65,536 entries.
// Instead, the score is a sum of three small tables, and of a fourth one for pairs that need more
// precision.
internal sealed class PairScoreTable
{
    // A cross score with this bit means that there is a precise table for the pair.
    private const int PreciseMark = 1;

    private readonly int _usualScore;
    private readonly byte[]?[] _preciseScores;
    private readonly byte[] _firstScores;
    private readonly byte[] _secondScores;
    private readonly byte[] _crossScores;

    // The four precise tables are for the ranges 0x00, 0x20, 0x40 and 0x60 of the second byte. The
    // upper half of the bytes shares them with the lower half.
    public PairScoreTable(int usualScore, byte[]?[] preciseScores, byte[] firstScores, byte[] secondScores, byte[] crossScores)
    {
        _usualScore = usualScore;
        _preciseScores = preciseScores;
        _firstScores = firstScores;
        _secondScores = secondScores;
        _crossScores = crossScores;
    }

    // Whether the encoding uses the pair at all.
    public bool Contains(byte first, byte second)
    {
        return _crossScores[GetCrossIndex(first, second)] != 0;
    }

    public int GetScore(byte first, byte second)
    {
        // The highest bit separates pairs of two high bytes from others better if the index depends
        // on both.
        var firstScore = _firstScores[first ^ (second & 0x80)];
        var crossScore = _crossScores[GetCrossIndex(first, second)];
        var lastScore = (crossScore & PreciseMark) == 0
            ? _usualScore
            : _preciseScores[(second & 0x60) >> 5]![((first & 0x1F) << 5) | (second & 0x1F)];
        return firstScore + _secondScores[second] + crossScore + lastScore;
    }

    // The upper halves of both bytes.
    private static int GetCrossIndex(byte first, byte second)
    {
        return (first & 0xF0) | (second >> 4);
    }
}
