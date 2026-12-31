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
using System.Collections.Generic;
using System.Linq;

namespace HyperText.Parsing;

// One search through a text. It looks for pairs of bytes that say something about the encoding, and
// stops as soon as there is a clear winner.
internal ref struct EncodingDetection
{
    // Seven-bit encodings are only possible in the first part of a text. The search is slower
    // there. Each part gets longer if such an encoding is still likely at the end.
    private const int SlowPartLength = 16 * 1_024;
    private const int MaximumLength = 256 * 1_024;

    // Text in tags often has another encoding, so only a few of its pairs count, and with less
    // weight.
    private const int MaximumTagPairCount = 12;
    private const int TagWeightShift = 4;

    // With that many pairs, a clear result counts even if it is unusual.
    private const int StrongPairCount = 6;

    private const int MinimumRestLength = 800;
    private const int MaximumSynchronizationLength = 192;

    // The final comparison of a few candidates looks at many pairs.
    private const int ComparisonPairCount = 1_000;
    private const int MinimumComparisonLength = 64 * 1_024;

    // The second byte of a pair at the end of the text.
    private const byte MissingByte = (byte)' ';

    // Everything except printable ASCII characters, tabs, line breaks and form feeds.
    private static readonly SearchValues<byte> UnusualBytes = SearchValues.Create(CreateUnusualBytes(""u8));

    // The same with the characters that start a sequence in UTF-7 and HZ.
    private static readonly SearchValues<byte> UnusualBytesAndStarts = SearchValues.Create(CreateUnusualBytes("+~"u8));

    private readonly ReadOnlySpan<byte> _text;

    // The part of the text that is searched.
    private readonly ReadOnlySpan<byte> _start;
    private readonly EncodingHints? _hints;
    private readonly DetectionPass _pass;

    private readonly EncodingStatistics _statistics;
    private readonly EncodingScores _scores;
    private readonly EncodingExpectations _expectations;
    private readonly PairScorer _scorer;

    private SearchValues<byte> _interestingBytes = UnusualBytesAndStarts;
    private int _position;
    private int _tagPairCount;
    private bool _hasIgnoredTagText;

    public EncodingDetection(ReadOnlySpan<byte> text, EncodingHints? hints, DetectionPass pass)
    {
        _text = text;
        _start = text[..Math.Min(text.Length, MaximumLength)];
        _hints = hints;
        _pass = pass;
        _statistics = EncodingStatistics.Instance;
        _scores = new EncodingScores();
        _expectations = new EncodingExpectations(hints, _statistics, _scores);
        _scorer = new PairScorer(_statistics, _expectations, _scores);
    }

    // The text must not be empty.
    public EncodingDetectionResult Run()
    {
        var mark = FirstBytesCheck.Run(_text, _scores);
        Search();
        _scorer.Update(_start, _position, PruneReason.TextEnd);
        if (_hasIgnoredTagText && _scores.Best is EncodingCandidate.Ascii)
        {
            return new EncodingDetection(_text, _hints, DetectionPass.WithTags).Run();
        }

        // The frequent groups of letters are as good as a large distance between the scores.
        var hasProvenLanguage = _scorer.HasOtherLatinLanguage && IsLatinEncoding(_scores.Best);
        if (hasProvenLanguage)
        {
            _scorer.IsReliable = true;
        }

        var isExpected = hasProvenLanguage || IsExpected(mark);
        if (!_scorer.IsReliable || !isExpected)
        {
            ScoreAccents();
        }

        var best = GetResult(_scores.Best);
        var secondBest = GetResult(_scores.SecondBest);
        if (_scorer.IsReliable && isExpected)
        {
            return new EncodingDetectionResult(best, secondBest, true);
        }

        // In the middle of a text in a seven-bit encoding, the escape sequences would be missing.
        var isRepeatable = _pass is not DetectionPass.Middle && !EncodingCandidateInfo.GetInfo(best).Traits.HasFlag(CandidateTraits.SevenBit);
        return isRepeatable
            ? CompareWithMiddle(best, secondBest, mark)
            : new EncodingDetectionResult(best, secondBest, _scorer.IsReliable && isExpected);
    }

    private static byte[] CreateUnusualBytes(ReadOnlySpan<byte> additionalBytes)
    {
        var bytes = new List<byte>();
        for (var i = 0; i <= byte.MaxValue; i++)
        {
            var value = (byte)i;
            if (additionalBytes.Contains(value) || value is not (>= (byte)' ' and < 0x7F or (byte)'\t' or (byte)'\n' or (byte)'\f' or (byte)'\r'))
            {
                bytes.Add(value);
            }
        }

        return [.. bytes];
    }

    private void Search()
    {
        var partLength = Math.Min(_text.Length, SlowPartLength);
        while (true)
        {
            var limit = Math.Min(partLength, _start.Length) - 1;
            SearchSlowly(limit);
            var hasLastByte = AddLastByte();
            _scorer.Update(_start, _position, PruneReason.SlowPartEnd);
            if (_scorer.IsDone)
            {
                return;
            }

            if (!_scores.HasActive(CandidateTraits.SevenBit) || _position >= _start.Length - 1)
            {
                SearchQuickly();
                if (!hasLastByte)
                {
                    AddLastByte();
                }

                return;
            }

            partLength += SlowPartLength;
            if (!_scores.HasActive(CandidateTraits.Utf7 | CandidateTraits.Hz))
            {
                _interestingBytes = UnusualBytes;
            }
        }
    }

    // Looks for all interesting bytes.
    private void SearchSlowly(int limit)
    {
        while (_position < limit)
        {
            var distance = _text[_position..limit].IndexOfAny(_interestingBytes);
            if (distance < 0)
            {
                _position = limit;
                return;
            }

            _position += distance;
            var weightShift = 0;
            if (_pass is DetectionPass.First && TagTextScanner.IsInsideTag(_text, _position, limit))
            {
                if (_tagPairCount >= MaximumTagPairCount)
                {
                    _hasIgnoredTagText = true;
                    _position = TagTextScanner.FindTagEnd(_text, _position, limit);
                    continue;
                }

                weightShift = TagWeightShift;
                _tagPairCount++;
            }

            var hasNewScores = AddPair(weightShift);
            if (hasNewScores && (_scorer.IsDone || !_scores.HasActive(CandidateTraits.SevenBit)))
            {
                return;
            }
        }
    }

    // Looks only for bytes from 0x80 on, which is several times faster.
    private void SearchQuickly()
    {
        var limit = _start.Length - 1;
        while (_position < limit && !_scorer.IsDone)
        {
            var distance = _start[_position..].IndexOfAnyInRange((byte)0x80, (byte)0xFF);
            if (distance < 0)
            {
                _position = GetQuickSearchEnd();
                return;
            }

            _position += distance;
            if (_position < limit)
            {
                AddPair(0);
            }
        }
    }

    // Chromium looks at four bytes at once. The last step can go past the last byte, which is
    // ignored then.
    private readonly int GetQuickSearchEnd()
    {
        const int StepLength = 4;
        var lastStart = _start.Length - StepLength;
        var stepCount = _position <= lastStart
            ? (lastStart - _position) / StepLength + 1
            : 0;
        return Math.Max(_position + stepCount * StepLength, _start.Length - 1);
    }

    // The searches end before the last byte. The result is false if that byte is not interesting,
    // or if the search ended earlier.
    private readonly bool AddLastByte()
    {
        if (_position != _text.Length - 1 || !_interestingBytes.Contains(_text[_position]))
        {
            return false;
        }

        var pair = new BytePair(_text[_position], MissingByte, _position, 0);
        _scorer.Add(_start, pair, IsAsciiStart(pair.First));
        return true;
    }

    // Adds the pair at the current position and continues after it. The result is true if the
    // scores changed.
    private bool AddPair(int weightShift)
    {
        var pair = new BytePair(_text[_position], _text[_position + 1], _position, weightShift);
        var isAsciiPair = IsAsciiStart(pair.First);
        _position += isAsciiPair
            ? 1
            : 2;
        return _scorer.Add(_start, pair, isAsciiPair);
    }

    private static bool IsAsciiStart(byte value)
    {
        return value is (byte)'+' or (byte)'~';
    }

    // Whether the result is usual for a text of this origin. Anything else needs more evidence.
    private readonly bool IsExpected(EncodingCandidate? mark)
    {
        var best = _scores.Best;
        var isExpected = mark is null
            ? EncodingCandidateInfo.AreCompatible(EncodingCandidate.Iso88591, best) || IsFrequentInDomain(best)
            : EncodingCandidateInfo.AreCompatible(mark, best);
        return isExpected
            || (_pass is DetectionPass.Middle && _scorer.IsReliable && IsMultiByteEncoding(best) && _scorer.OtherPairs.Count >= StrongPairCount);
    }

    private readonly bool IsFrequentInDomain(EncodingCandidate candidate)
    {
        return _expectations.DomainCandidate is not null && EncodingCandidateInfo.AreCompatible(_expectations.DomainCandidate, candidate);
    }

    private static bool IsLatinEncoding(EncodingCandidate candidate)
    {
        return EncodingCandidateInfo.AreCompatible(EncodingCandidate.Iso88591, candidate)
            || EncodingCandidateInfo.AreCompatible(EncodingCandidate.Iso88592, candidate)
            || EncodingCandidateInfo.AreCompatible(EncodingCandidate.Windows1250, candidate)
            || EncodingCandidateInfo.AreCompatible(EncodingCandidate.Iso885913, candidate);
    }

    private static bool IsMultiByteEncoding(EncodingCandidate candidate)
    {
        return EncodingCandidateInfo.AreCompatible(EncodingCandidate.Utf8, candidate)
            || EncodingCandidateInfo.GetInfo(candidate).Base is EncodingCandidate.EucJp or EncodingCandidate.ShiftJis or EncodingCandidate.Big5 or EncodingCandidate.Gb2312 or EncodingCandidate.EucKr;
    }

    // Raises encodings with accents for every accented letter between ASCII letters, and lowers
    // them for long sequences of other bytes.
    private readonly void ScoreAccents()
    {
        var hasChange = false;
        for (var i = 0; i < _scorer.OtherPairs.Count; i++)
        {
            var offset = _scorer.OtherPairs[i].Offset;
            var isAfterHighByte = GetByte(offset - 1) >= 0x80;
            var isLetter = (GetByte(offset) & 0x40) != 0;
            var isBeforeHighByte = GetByte(offset + 1) >= 0x80;
            var hasDistantHighByte = GetByte(offset + 2) >= 0x80;
            if (isLetter && !isAfterHighByte && !isBeforeHighByte && !hasDistantHighByte)
            {
                hasChange |= RaiseAccentEncodings(EncodingScores.GentlePairBonus);
            }
            else if (isLetter && isAfterHighByte && isBeforeHighByte && hasDistantHighByte)
            {
                hasChange |= RaiseAccentEncodings(-EncodingScores.GentlePairBonus);
            }
        }

        if (hasChange)
        {
            _scores.Rank();
            _scores.RemoveDistant(EncodingScores.FinalDistance, false);
            _scorer.UpdateReliability();
        }
    }

    private readonly byte GetByte(int position)
    {
        return position >= 0 && position < _text.Length
            ? _text[position]
            : MissingByte;
    }

    // The result is true if such an encoding is still possible.
    private readonly bool RaiseAccentEncodings(int points)
    {
        var isFound = false;
        foreach (var candidate in _scores.Active)
        {
            if (EncodingCandidateInfo.GetInfo(candidate).Traits.HasFlag(CandidateTraits.HighAccents))
            {
                _scores.Raise(candidate, points);
                isFound = true;
            }
        }

        return isFound;
    }

    // Both kinds of damaged UTF-8 have the same result.
    private static EncodingCandidate GetResult(EncodingCandidate candidate)
    {
        return candidate is EncodingCandidate.MixedUtf8
            ? EncodingCandidate.DoubleUtf8
            : candidate;
    }

    // Repeats the search in the second half of the rest. If both results are not the same, a simple
    // comparison decides.
    private readonly EncodingDetectionResult CompareWithMiddle(EncodingCandidate best, EncodingCandidate secondBest, EncodingCandidate? mark)
    {
        var restLength = _text.Length - _position;
        if (restLength <= MinimumRestLength)
        {
            return new EncodingDetectionResult(best, secondBest, _scorer.IsReliable);
        }

        var middle = FindMiddle(restLength);
        var middleResult = new EncodingDetection(_text[middle..], _hints, DetectionPass.Middle).Run();
        var middleCandidate = middleResult.Candidate;
        var isMiddleAscii = middleCandidate is EncodingCandidate.Ascii;
        if (!isMiddleAscii && middleResult.IsReliable && _scorer.IsReliable && EncodingCandidateInfo.AreCompatible(best, middleCandidate))
        {
            var larger = EncodingCandidateInfo.GetLarger(best, middleCandidate);
            return new EncodingDetectionResult(larger, secondBest, true);
        }

        var isMarkCompatible = EncodingCandidateInfo.AreCompatible(mark, middleCandidate);
        if (middleResult.IsReliable && !isMiddleAscii && EncodingCandidateInfo.AreCompatible(best, middleCandidate) && isMarkCompatible)
        {
            var larger = EncodingCandidateInfo.GetLarger(mark, middleCandidate);
            return new EncodingDetectionResult(larger, secondBest, true);
        }

        var candidates = new List<EncodingCandidate>();
        EncodingCandidate?[] possibleCandidates = [best, secondBest, middleCandidate, middleResult.SecondCandidate, mark, _expectations.DomainCandidate];
        foreach (var candidate in possibleCandidates)
        {
            if (candidate is not null && !candidates.Contains(candidate.Value))
            {
                candidates.Add(candidate.Value);
            }
        }

        return new EncodingDetectionResult(CompareAll(candidates), secondBest, middleResult.IsReliable);
    }

    // The position is even, because the text could be UTF-16. It is after an ASCII character if
    // possible.
    private readonly int FindMiddle(int restLength)
    {
        var middle = (_position + restLength / 2) & ~1;
        var start = Math.Max(middle - MaximumSynchronizationLength, _position);
        var asciiIndex = _text[start..middle].LastIndexOfAnyInRange((byte)0, (byte)0x7F);
        return asciiIndex < 0
            ? middle
            : (start + asciiIndex + 1) & ~1;
    }

    // Adds up the scores of all pairs in a large part of the text.
    private readonly EncodingCandidate CompareAll(List<EncodingCandidate> candidates)
    {
        var sums = new int[candidates.Count];
        var pairCount = 0;
        var minimumEnd = Math.Min(_text.Length, MinimumComparisonLength) - 1;
        var limit = _start.Length - 1;
        var position = 0;
        while (position < limit && !(pairCount > ComparisonPairCount && position > minimumEnd))
        {
            var distance = _text[position..limit].IndexOfAnyInRange((byte)0x80, (byte)0xFF);
            if (distance < 0)
            {
                break;
            }

            position += distance;
            for (var i = 0; i < sums.Length; i++)
            {
                sums[i] += _statistics.GetPairScores(candidates[i]).GetScore(_text[position], _text[position + 1]);
            }

            position += 2;
            pairCount++;
        }

        return candidates[sums.IndexOf(sums.Max())];
    }
}
