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

// Distinguishes the encodings of western, central European and Baltic languages. The accents alone
// look the same there, so this check uses the frequent groups of three letters.
internal sealed class LatinLanguageCheck
{
    private const int BlockLength = 32;
    private const int GroupLength = 3;
    private const int GroupBonus = 2 * EncodingScores.Doubling;

    // While the check only searches, it always looks at the block around every eighth pair.
    private const int SearchInterval = 8;

    private readonly EncodingStatistics _statistics;
    private readonly bool _isSearching;

    // Every block counts once.
    private int _checkedEnd;

    // Whether a text in another language than the western ones was found.
    public bool IsActive { get; private set; }

    public LatinLanguageCheck(EncodingStatistics statistics, bool isSearching)
    {
        _statistics = statistics;
        _isSearching = isSearching;
    }

    // The index is the number of the pair among the new ones.
    public void Run(ReadOnlySpan<byte> text, BytePair pair, int index, EncodingScores scores)
    {
        if (!IsActive && !(_isSearching && IsCandidate(text, pair.Offset, index)))
        {
            return;
        }

        var start = pair.Offset & ~(BlockLength - 1);
        if (start < _checkedEnd)
        {
            return;
        }

        IsActive |= CheckBlock(text, start, scores);
        _checkedEnd = start + BlockLength;
    }

    private bool IsCandidate(ReadOnlySpan<byte> text, int offset, int index)
    {
        if (index % SearchInterval == 0 || offset - 1 + GroupLength > text.Length)
        {
            return true;
        }

        return _statistics.GetLanguageGroup(text[(offset - 1)..]) is LatinLanguageGroup.CentralEuropean or LatinLanguageGroup.Baltic;
    }

    // The result is true if other languages are more likely than the western ones.
    private bool CheckBlock(ReadOnlySpan<byte> text, int start, EncodingScores scores)
    {
        var balance = 0;
        var end = Math.Min(start + BlockLength, text.Length - GroupLength + 1);
        for (var i = start; i < end; i++)
        {
            var group = _statistics.GetLanguageGroup(text[i..]);
            switch (group)
            {
                case LatinLanguageGroup.None:
                    break;
                case LatinLanguageGroup.Western:
                    scores.Raise(EncodingCandidate.Iso88591, GroupBonus);
                    scores.Raise(EncodingCandidate.Windows1252, GroupBonus);
                    scores.Raise(EncodingCandidate.Iso885915, GroupBonus);
                    balance--;
                    break;
                case LatinLanguageGroup.CentralEuropean:
                    scores.Raise(EncodingCandidate.Iso88592, GroupBonus);
                    scores.Raise(EncodingCandidate.Windows1250, GroupBonus);
                    balance++;
                    break;
                case LatinLanguageGroup.Baltic:
                    scores.Raise(EncodingCandidate.Iso885913, GroupBonus);
                    scores.Raise(EncodingCandidate.Windows1257, GroupBonus);
                    scores.Raise(EncodingCandidate.Iso88594, GroupBonus);
                    scores.Raise(EncodingCandidate.Iso885910, GroupBonus);
                    balance++;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(text), group, "The language group is unknown.");
            }
        }

        return balance > 0;
    }
}
