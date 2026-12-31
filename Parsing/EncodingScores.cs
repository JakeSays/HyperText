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

// The scores of all candidates during one search. A score is the logarithm of a probability, so
// evidence is added or subtracted. Candidates that fall too far behind leave the competition.
internal sealed class EncodingScores
{
    // The points for twice the probability. All other amounts are multiples or fractions of it.
    public const int Doubling = 30;

    public const int PairBonus = 20 * Doubling;
    public const int PairPenalty = 20 * Doubling;
    public const int GentlePairBonus = 2 * Doubling;
    public const int GentlePairPenalty = 2 * Doubling;
    public const int SequenceBonus = 4 * Doubling;
    public const int FamilyDistance = 2 * Doubling;

    // The distance to the best candidate at which others leave. It starts wide and gets smaller.
    public const int FinalDistance = 10 * Doubling;
    private const int InitialDistance = 4 * FinalDistance;

    // Enough distance between the first and the second candidate for a reliable result.
    private const int ReliableDistance = 10 * Doubling;

    private readonly int[] _scores = new int[EncodingCandidateInfo.Count];
    private readonly int[] _hintScores = new int[EncodingCandidateInfo.Count];
    private readonly EncodingCandidate[] _active = new EncodingCandidate[EncodingCandidateInfo.Count];
    private int _activeCount;
    private int _distance = InitialDistance;
    private int _bestScore = -1;
    private int _secondScore = -1;

    // Can also be changed at the end, when the bytes prove that a related encoding is right.
    public EncodingCandidate Best { get; set; } = EncodingCandidate.Ascii;

    // The best candidate of another family.
    public EncodingCandidate SecondBest { get; private set; } = EncodingCandidate.Ascii;

    // What the candidates in the competition have in common, for a quick decision about special
    // treatment.
    public CandidateTraits ActiveTraits { get; private set; } = ~CandidateTraits.None;

    public ReadOnlySpan<EncodingCandidate> Active => _active.AsSpan(0, _activeCount);

    public bool IsBestReliable => _bestScore - _secondScore >= ReliableDistance;

    public EncodingScores()
    {
        foreach (var candidate in Enum.GetValues<EncodingCandidate>())
        {
            if (!EncodingCandidateInfo.GetInfo(candidate).Traits.HasFlag(CandidateTraits.Indic))
            {
                _active[_activeCount] = candidate;
                _activeCount++;
            }
        }
    }

    public int GetScore(EncodingCandidate candidate)
    {
        return _scores[(int)candidate];
    }

    public void Set(EncodingCandidate candidate, int score)
    {
        _scores[(int)candidate] = score;
    }

    public void Raise(EncodingCandidate candidate, int points)
    {
        _scores[(int)candidate] += points;
    }

    public void Lower(EncodingCandidate candidate, int points)
    {
        _scores[(int)candidate] -= points;
    }

    // For an encoding that has not shown its characteristic bytes yet.
    public void RemoveBonus(EncodingCandidate candidate)
    {
        _scores[(int)candidate] = Math.Min(0, _scores[(int)candidate]);
    }

    public void RaiseUtf16And32(int points)
    {
        Raise(EncodingCandidate.Utf16BigEndian, points);
        Raise(EncodingCandidate.Utf16LittleEndian, points);
        Raise(EncodingCandidate.Utf32BigEndian, points);
        Raise(EncodingCandidate.Utf32LittleEndian, points);
    }

    public void LowerUtf16And32(int points)
    {
        LowerUtf16(points);
        LowerUtf32(points);
    }

    public void LowerUtf16(int points)
    {
        Lower(EncodingCandidate.Utf16BigEndian, points);
        Lower(EncodingCandidate.Utf16LittleEndian, points);
    }

    public void LowerUtf32(int points)
    {
        Lower(EncodingCandidate.Utf32BigEndian, points);
        Lower(EncodingCandidate.Utf32LittleEndian, points);
    }

    public bool HasActive(CandidateTraits traits)
    {
        return (ActiveTraits & traits) is not CandidateTraits.None;
    }

    // Marks everything up to now as the effect of hints.
    public void StoreHintScores()
    {
        _scores.CopyTo(_hintScores, 0);
    }

    // The hints are too strong for a text with only a few pairs, so just a fraction of them stays.
    public void WeakenHints(int numerator, int denominator)
    {
        for (var i = 0; i < _scores.Length; i++)
        {
            _scores[i] += _hintScores[i] * numerator / denominator - _hintScores[i];
        }
    }

    // Finds the best candidates. If all scores are negative, the previous ones stay.
    public void Rank()
    {
        _bestScore = -1;
        _secondScore = -1;
        foreach (var candidate in Active)
        {
            var score = GetScore(candidate);
            if (_bestScore < score)
            {
                if (!EncodingCandidateInfo.AreRelated(Best, candidate))
                {
                    _secondScore = _bestScore;
                    SecondBest = Best;
                }

                _bestScore = score;
                Best = candidate;
            }
            else if (_secondScore < score && !EncodingCandidateInfo.AreRelated(Best, candidate))
            {
                _secondScore = score;
                SecondBest = candidate;
            }
        }
    }

    // Returns the distance for the next removal, and makes that for the following one smaller. If
    // the text did not contain anything new except ASCII pairs, the step is small.
    public int ReduceDistance(bool hasOtherPairs)
    {
        // Bytes that are not text can have too much weight at first, and would remove the right
        // encoding.
        var distance = Best is EncodingCandidate.Binary
            ? 2 * _distance
            : _distance;
        if (_distance > FinalDistance)
        {
            _distance -= hasOtherPairs
                ? FinalDistance
                : FinalDistance / 2;
        }

        return distance;
    }

    // Removes the candidates that are too far behind the best one. At the end of the first part of
    // a text, that includes seven-bit encodings whose typical bytes are missing.
    public void RemoveDistant(int distance, bool removesUnseenSevenBit)
    {
        var minimumScore = _bestScore - distance;
        var count = 0;
        ActiveTraits = CandidateTraits.None;
        foreach (var candidate in Active)
        {
            var score = GetScore(candidate);
            var traits = EncodingCandidateInfo.GetInfo(candidate).Traits;
            var isUnseen = removesUnseenSevenBit && traits.HasFlag(CandidateTraits.SevenBit) && score <= 0 && candidate != Best;
            if (score < minimumScore || isUnseen)
            {
                continue;
            }

            ActiveTraits |= traits;
            _active[count] = candidate;
            count++;
        }

        _activeCount = count;
    }

    // Whether only members of one family are left.
    public bool HasSingleFamily()
    {
        foreach (var candidate in Active)
        {
            if (!EncodingCandidateInfo.AreRelated(_active[0], candidate))
            {
                return false;
            }
        }

        return true;
    }
}
