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

// Collects the interesting pairs of a text and turns them into scores.
internal sealed class PairScorer
{
    private const int PairsPerUpdate = 8;
    private const int MinimumUpdateCount = 3;

    // After that many pairs, a plus sign, a tilde or a NUL does not mean anything new.
    private const int MaximumWeakPairCount = 16;

    // The first pairs also raise the encoding that they are most frequent in.
    private const int LikelyPairCount = 16;
    private const int SmallBonus = EncodingScores.Doubling / 2;

    // With fewer pairs than that, the hints have less weight. Three parts of twelve always stay.
    private const int FullHintPairCount = 12;
    private const int MinimumHintParts = 3;

    private const int RepeatedKindShift = 2;
    private const int RecentPairCount = 4;

    // For a result that the bytes prove.
    private const int CorrectionBonus = 2 * EncodingScores.PairBonus;
    private const int IncompleteTextPenalty = 2 * EncodingScores.GentlePairPenalty;
    private const int MissingCharacterPenalty = 8 * EncodingScores.PairPenalty;

    // The encodings for which the order of the pairs matters.
    private const CandidateTraits SequenceTraits = CandidateTraits.Iso2022 | CandidateTraits.Binary | CandidateTraits.Utf8 | CandidateTraits.DoubleUtf8 | CandidateTraits.Utf16Or32 | CandidateTraits.EucJp;

    // The encodings that ASCII pairs and control characters can prove.
    private const CandidateTraits SevenBitTextTraits = CandidateTraits.Iso2022 | CandidateTraits.Binary | CandidateTraits.Utf7 | CandidateTraits.Hz;

    private readonly EncodingStatistics _statistics;
    private readonly EncodingExpectations _expectations;
    private readonly EncodingScores _scores;
    private readonly LatinLanguageCheck _languageCheck;

    private readonly Utf8SequenceCheck _utf8Check = new();
    private readonly DoubleUtf8SequenceCheck _doubleUtf8Check = new();
    private readonly Iso2022SequenceCheck _iso2022Check = new();
    private readonly HzSequenceCheck _hzCheck = new();
    private readonly Utf7SequenceCheck _utf7Check = new();
    private readonly EucJpSequenceCheck _eucJpCheck = new();
    private readonly BinaryCheck _binaryCheck = new();

    private readonly BytePairList _asciiPairs = new();

    // Pairs that were seen a moment ago do not count again.
    private readonly int[] _recentPairs = new int[RecentPairCount];
    private int _nextRecentPair;

    private int _updateCount;
    private bool _hasWeakenedHints;
    private bool _hasSymbolBytes;

    // The pairs that start with a control character or a byte from 0x80 on.
    public BytePairList OtherPairs { get; } = new();

    // Whether more text cannot change the result.
    public bool IsDone { get; private set; }

    public bool IsReliable { get; set; }

    public bool HasOtherLatinLanguage => _languageCheck.IsActive;

    public PairScorer(EncodingStatistics statistics, EncodingExpectations expectations, EncodingScores scores)
    {
        _statistics = statistics;
        _expectations = expectations;
        _scores = scores;
        _languageCheck = new LatinLanguageCheck(statistics, expectations.NeedsLanguageCheck);
        _recentPairs.AsSpan().Fill(-1);
    }

    // The result is true if the scores changed.
    public bool Add(ReadOnlySpan<byte> text, BytePair pair, bool isAsciiPair)
    {
        var pairs = isAsciiPair
            ? _asciiPairs
            : OtherPairs;
        if (pairs.Count > MaximumWeakPairCount && pair.First is (byte)'+' or (byte)'~' or 0)
        {
            return false;
        }

        if (!pairs.IsFull)
        {
            pairs.Add(pair);
        }
        else if (!isAsciiPair)
        {
            IsDone = true;
        }

        if (!IsDone && pairs.Count % PairsPerUpdate != 0)
        {
            return false;
        }

        Update(text, pair.Offset + 2, PruneReason.Usual);
        return true;
    }

    // Adds the pairs since the last call to the scores, and removes candidates. The position is the
    // first byte that was not looked at.
    public void Update(ReadOnlySpan<byte> text, int position, PruneReason reason)
    {
        var isFinal = reason is PruneReason.TextEnd;
        if (isFinal)
        {
            WeakenHints();
        }

        _updateCount++;
        if (!isFinal)
        {
            if (_scores.Active.Length <= 1)
            {
                IsDone = true;
                return;
            }

            if (!_asciiPairs.HasNew && !OtherPairs.HasNew)
            {
                return;
            }
        }

        var countedPairCount = AddPairScores(text);
        AddSequenceScores(text, position);
        _asciiPairs.MarkScored();
        OtherPairs.MarkScored();
        if (isFinal)
        {
            RunFinalChecks(text);
        }

        _scores.Rank();
        var distance = _scores.ReduceDistance(countedPairCount > 0);
        _scores.RemoveDistant(distance, reason is PruneReason.SlowPartEnd);
        if (isFinal)
        {
            CorrectBest();
        }

        UpdateReliability();
    }

    public void UpdateReliability()
    {
        IsReliable = OtherPairs.Count == 0 || _scores.IsBestReliable || IsSinglePairTypical();

        // Members of one family do not compete, so waiting for a decision between them is
        // pointless.
        var activeCount = _scores.Active.Length;
        if (activeCount == 1 || (activeCount is 2 or 3 && _updateCount >= MinimumUpdateCount && _scores.HasSingleFamily()))
        {
            IsReliable = true;
            IsDone = true;
        }
    }

    private bool IsSinglePairTypical()
    {
        return OtherPairs.Count == 1 && _statistics.GetLikelyCandidate(OtherPairs[0].First, OtherPairs[0].Second) == _scores.Best;
    }

    private void WeakenHints()
    {
        if (_hasWeakenedHints || OtherPairs.Count >= FullHintPairCount)
        {
            return;
        }

        var parts = Math.Max(MinimumHintParts, OtherPairs.Count + 1);
        _scores.WeakenHints(parts, FullHintPairCount);
        _hasWeakenedHints = true;
    }

    // Returns the number of pairs that had an effect.
    private int AddPairScores(ReadOnlySpan<byte> text)
    {
        var countedPairCount = 0;
        var hasHighByte = false;
        var previousIsHigh = false;
        BytePair? previousInvalidPair = null;
        for (var i = OtherPairs.ScoredCount; i < OtherPairs.Count; i++)
        {
            var pair = OtherPairs[i];
            var isHigh = IsHighPair(pair);
            var isInHighText = OtherPairs.IsConsecutive(i) && (isHigh || previousIsHigh);
            previousIsHigh = isHigh;
            hasHighByte |= pair.First >= 0x80;
            _hasSymbolBytes |= pair.First is >= 0x80 and < 0xA0;
            if (IsRecent(pair))
            {
                continue;
            }

            countedPairCount++;
            _scores.Raise(_expectations.Favorite, SmallBonus >> pair.WeightShift);
            _scores.Raise(_expectations.SecondFavorite, SmallBonus >> pair.WeightShift);

            // The same invalid pair twice in a row only counts once.
            var isRepeated = previousInvalidPair is { } previous && previous.First == pair.First && previous.Second == pair.Second;
            if (AddPairScore(pair, isInHighText, isRepeated))
            {
                previousInvalidPair = pair;
            }

            if (i < LikelyPairCount)
            {
                var likelyCandidate = _statistics.GetLikelyCandidate(pair.First, pair.Second);
                _scores.Raise(likelyCandidate, SmallBonus >> pair.WeightShift);
            }

            _languageCheck.Run(text, pair, i - OtherPairs.ScoredCount, _scores);
        }

        // Control characters alone are not a sign of an encoding with two bytes per character.
        if (countedPairCount > 0 && !hasHighByte)
        {
            LowerTwoByteEncodings(EncodingScores.GentlePairPenalty * countedPairCount);
        }

        return countedPairCount;
    }

    // The result is true if the pair is invalid in an encoding and had an effect there.
    private bool AddPairScore(BytePair pair, bool isInHighText, bool isRepeated)
    {
        var isInvalid = false;
        foreach (var candidate in _scores.Active)
        {
            var shift = candidate is EncodingCandidate.Binary && !_binaryCheck.AddKind(pair)
                ? RepeatedKindShift
                : 0;
            var pairScores = _statistics.GetPairScores(candidate);
            if (pairScores.Contains(pair.First, pair.Second))
            {
                _scores.Raise(candidate, pairScores.GetScore(pair.First, pair.Second) >> shift >> pair.WeightShift);
            }
            else if (!isRepeated)
            {
                _scores.Lower(candidate, EncodingScores.PairPenalty >> pair.WeightShift);
                isInvalid = true;
            }

            // Distinguishes Cyrillic, Arabic, Greek, Hebrew and Thai from encodings with accents.
            if (isInHighText && EncodingCandidateInfo.GetInfo(candidate).Traits.HasFlag(CandidateTraits.HighAlphabet))
            {
                _scores.Raise(candidate, SmallBonus >> pair.WeightShift);
            }
        }

        return isInvalid;
    }

    // Whether both bytes are in the range of letters.
    private static bool IsHighPair(BytePair pair)
    {
        return pair.First >= 0xC0 && pair.Second >= 0xC0;
    }

    private bool IsRecent(BytePair pair)
    {
        // Control characters are often followed by random bytes.
        var secondMask = pair.First < 0x20
            ? 0xF0
            : 0xFF;
        var value = (pair.First << 8) | (pair.Second & secondMask);
        if (_recentPairs.AsSpan().Contains(value))
        {
            return true;
        }

        _recentPairs[_nextRecentPair] = value;
        _nextRecentPair = (_nextRecentPair + 1) % RecentPairCount;
        return false;
    }

    private void LowerTwoByteEncodings(int points)
    {
        foreach (var candidate in _scores.Active)
        {
            if (EncodingCandidateInfo.GetInfo(candidate).Traits.HasFlag(CandidateTraits.TwoByte))
            {
                _scores.Lower(candidate, points);
            }
        }
    }

    // For the encodings that need more than statistics about pairs.
    private void AddSequenceScores(ReadOnlySpan<byte> text, int position)
    {
        if (_scores.HasActive(CandidateTraits.Utf7 | CandidateTraits.Hz) && _asciiPairs.HasNew)
        {
            CheckAsciiPairs(text);
        }

        if (!_scores.HasActive(SequenceTraits) || !OtherPairs.HasNew)
        {
            return;
        }

        var weightShift = CheckOtherPairs();
        if (_scores.HasActive(CandidateTraits.Utf8))
        {
            _utf8Check.Run(OtherPairs, _scores, weightShift);
        }

        if (_scores.HasActive(CandidateTraits.DoubleUtf8))
        {
            _doubleUtf8Check.Run(OtherPairs, _scores, weightShift);
        }

        if (_scores.HasActive(CandidateTraits.Iso2022))
        {
            _iso2022Check.Run(OtherPairs, _scores);
        }

        if (_scores.HasActive(CandidateTraits.Hz))
        {
            _hzCheck.Run(_asciiPairs, _scores);
        }

        if (_scores.HasActive(CandidateTraits.EucJp))
        {
            _eucJpCheck.Run(OtherPairs, _scores);
        }

        if (_scores.HasActive(CandidateTraits.Binary | CandidateTraits.Utf16Or32))
        {
            _binaryCheck.CheckDensity(OtherPairs, position, _scores);
        }
    }

    private void CheckAsciiPairs(ReadOnlySpan<byte> text)
    {
        foreach (var pair in _asciiPairs.New)
        {
            switch (pair.First)
            {
                case (byte)'+':
                    _utf7Check.CheckPair(text, pair, _scores);
                    break;
                case (byte)'~':
                    HzSequenceCheck.CheckPair(pair.Second, _scores);
                    break;
            }
        }

        _utf7Check.CheckStartCount(_scores);
    }

    // Returns the largest weight shift of the new pairs.
    private int CheckOtherPairs()
    {
        var weightShift = 0;
        for (var i = OtherPairs.ScoredCount; i < OtherPairs.Count; i++)
        {
            var pair = OtherPairs[i];
            weightShift = Math.Max(weightShift, pair.WeightShift);
            if (pair.First == 0 && pair.Second == 0)
            {
                CheckNullPair(pair.Offset);
            }
            else if (pair.First == 0 && pair.Offset % 2 != 0 && FirstBytesCheck.IsPrintableAscii(pair.Second))
            {
                // The NUL is the second byte of a character in little endian order.
                OtherPairs.MoveToEvenOffset(i);
            }
            else if (pair.First == 0xFF && pair.Second == 0xFF)
            {
                _scores.LowerUtf16And32(EncodingScores.PairPenalty);
            }

            if (_scores.HasActive(CandidateTraits.Binary))
            {
                _binaryCheck.CheckPair(pair, _scores);
            }
        }

        return weightShift;
    }

    // Two NULs are invalid in UTF-16. In UTF-32, the position shows the order of the bytes.
    private void CheckNullPair(int offset)
    {
        _scores.LowerUtf16(EncodingScores.PairPenalty);
        switch (offset % 4)
        {
            case 0:
                _scores.Lower(EncodingCandidate.Utf32LittleEndian, EncodingScores.PairPenalty);
                _scores.Raise(EncodingCandidate.Utf32BigEndian, EncodingScores.FamilyDistance);
                break;
            case 1 or 2:
                _scores.Lower(EncodingCandidate.Utf32BigEndian, EncodingScores.PairPenalty);
                _scores.Raise(EncodingCandidate.Utf32LittleEndian, EncodingScores.FamilyDistance);
                break;
        }
    }

    private void RunFinalChecks(ReadOnlySpan<byte> text)
    {
        if (!_utf8Check.IsComplete)
        {
            _scores.Lower(EncodingCandidate.Utf8, IncompleteTextPenalty);
        }

        if (!_doubleUtf8Check.IsComplete)
        {
            _scores.Lower(EncodingCandidate.DoubleUtf8, IncompleteTextPenalty);
        }

        if (!_utf8Check.HasCharacters)
        {
            _scores.Lower(EncodingCandidate.Utf8, MissingCharacterPenalty);
            _scores.Lower(EncodingCandidate.DoubleUtf8, MissingCharacterPenalty);
        }

        if (!_doubleUtf8Check.HasSequences)
        {
            _scores.Lower(EncodingCandidate.DoubleUtf8, MissingCharacterPenalty);
        }

        _binaryCheck.RunFinal(_scores);
        if (_scores.HasActive(CandidateTraits.Iso2022))
        {
            Iso2022SequenceCheck.RunFinal(text, OtherPairs, _scores);
        }
    }

    // Some encodings only differ in whether they use the bytes from 0x80 to 0x9F.
    private void CorrectBest()
    {
        if (OtherPairs.Count == 0 && (EncodingCandidateInfo.GetInfo(_scores.Best).Traits & SevenBitTextTraits) is CandidateTraits.None)
        {
            ReplaceBest(EncodingCandidate.Ascii);
        }

        EncodingCandidate? replacement = (_scores.Best, _hasSymbolBytes) switch
        {
            (EncodingCandidate.Iso88591, true) => EncodingCandidate.Windows1252,
            (EncodingCandidate.Iso88596, true) => EncodingCandidate.Windows1256,
            (EncodingCandidate.Iso88599, true) => EncodingCandidate.Windows1254,
            (EncodingCandidate.Iso885911, true) => EncodingCandidate.Windows874,
            (EncodingCandidate.Windows1252, false) => EncodingCandidate.Iso88591,
            (EncodingCandidate.Windows1254, false) => EncodingCandidate.Iso88599,
            (EncodingCandidate.Windows874, false) => EncodingCandidate.Iso885911,
            _ => null,
        };
        if (replacement is not null)
        {
            ReplaceBest(replacement.Value);
        }
    }

    private void ReplaceBest(EncodingCandidate candidate)
    {
        _scores.Best = candidate;
        _scores.Raise(candidate, CorrectionBonus);
    }
}
