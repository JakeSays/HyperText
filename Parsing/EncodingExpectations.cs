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

// What is likely before the detector looks at the text. The scores start with that.
internal sealed class EncodingExpectations
{
    private const int FullWeight = 100;
    private const int HalfWeight = 50;

    // The score of a pair is the sum of three numbers, so the same applies to the other statistics.
    private const int ScoresPerPair = 3;

    // Browsers do not use anything longer, because it could be an address instead.
    private const int MaximumDomainLength = 10;
    private const string GenericDomain = "com";

    // It is hard to tell Hungarian from western languages.
    private const string HungarianDomain = "hu";

    private readonly EncodingScores _scores;

    // These two get a few points with every pair, so that similar encodings do not overtake them.
    public EncodingCandidate Favorite { get; private set; } = EncodingCandidate.Windows1252;

    public EncodingCandidate SecondFavorite { get; private set; } = EncodingCandidate.Ascii;

    // The most frequent encoding of the top-level domain, or null if the domain is not in the table. If the domain is
    // missing, this is ASCII, which is compatible with every result.
    public EncodingCandidate? DomainCandidate { get; }

    // Whether the text could be in a central European or Baltic language.
    public bool NeedsLanguageCheck { get; private set; }

    public EncodingExpectations(EncodingHints? hints, EncodingStatistics statistics, EncodingScores scores)
    {
        _scores = scores;
        var topLevelDomain = GetTopLevelDomain(hints?.Domain);
        var domainScores = topLevelDomain.Length == 0
            ? null
            : EncodingHintTable.Instance.FindDomain(topLevelDomain);
        DomainCandidate = topLevelDomain.Length == 0
            ? EncodingCandidate.Ascii
            : FindMostLikely(domainScores);

        var hintCount = 0;
        if (hints?.OuterEncoding is not null && EncodingRegistry.FindEncoding(hints.OuterEncoding) is { } outerEncoding && EncodingCandidateInfo.Find(outerEncoding) is { } outerCandidate)
        {
            _scores.Raise(outerCandidate, EncodingScores.PairBonus * HalfWeight / FullWeight);
            hintCount++;
        }

        if (hints?.Language is not null && EncodingHintTable.Instance.FindLanguage(hints.Language) is { } languageScores)
        {
            Apply(languageScores, HalfWeight);
            hintCount++;
        }

        // The domain only counts if there is little else to go by.
        if (hintCount == 0)
        {
            ApplyDomain(domainScores, FullWeight);
            NeedsLanguageCheck |= topLevelDomain == HungarianDomain;
        }
        else if (hintCount == 1 && topLevelDomain != GenericDomain)
        {
            ApplyDomain(domainScores, HalfWeight);
        }

        if (hintCount == 0 && domainScores is null)
        {
            NeedsLanguageCheck = true;
            ApplyGeneralScores(statistics);
        }

        LowerExtendedEncodings();
        if (SecondFavorite == Favorite)
        {
            SecondFavorite = EncodingCandidate.Ascii;
        }

        _scores.StoreHintScores();
    }

    private static string GetTopLevelDomain(string? domain)
    {
        if (domain is null)
        {
            return "";
        }

        var name = domain[(domain.LastIndexOf('.') + 1)..];
        return name.Length > MaximumDomainLength
            ? ""
            : name.ToLowerInvariant();
    }

    private static EncodingCandidate? FindMostLikely(ReadOnlySpan<byte> scores)
    {
        if (scores.IsEmpty)
        {
            return null;
        }

        var best = 0;
        for (var i = 1; i < scores.Length; i++)
        {
            if (scores[i] > scores[best])
            {
                best = i;
            }
        }

        return (EncodingCandidate)best;
    }

    private void ApplyDomain(byte[]? domainScores, int weight)
    {
        SecondFavorite = Favorite;
        if (domainScores is not null)
        {
            Apply(domainScores, weight);
        }

        NeedsLanguageCheck |= Favorite is EncodingCandidate.Windows1252 or EncodingCandidate.Iso88591;
    }

    private void Apply(byte[] hintScores, int weight)
    {
        for (var i = 0; i < hintScores.Length; i++)
        {
            var candidate = (EncodingCandidate)i;
            var score = hintScores[i] * ScoresPerPair * weight / FullWeight;
            if (score > _scores.GetScore(candidate))
            {
                _scores.Set(candidate, score);
            }
        }

        SecondFavorite = Favorite;
        var mostLikely = FindMostLikely(hintScores)!.Value;
        Favorite = mostLikely is EncodingCandidate.Ascii
            ? EncodingCandidate.Windows1252
            : mostLikely;
    }

    // For a text that nothing is known about.
    private void ApplyGeneralScores(EncodingStatistics statistics)
    {
        for (var i = 0; i < EncodingCandidateInfo.Count; i++)
        {
            // Encodings with seven bits only count if the text has their escape sequences.
            var candidate = (EncodingCandidate)i;
            var score = EncodingCandidateInfo.GetInfo(candidate).Traits.HasFlag(CandidateTraits.SevenBit)
                ? 0
                : statistics.GetInitialScore(candidate) * ScoresPerPair;
            _scores.Set(candidate, score);
        }

        SetBelow(EncodingCandidate.DoubleUtf8, EncodingCandidate.Utf8);
    }

    // The larger one of two related encodings only wins if the text needs it.
    private void LowerExtendedEncodings()
    {
        SetBelow(EncodingCandidate.Windows932, EncodingCandidate.ShiftJis);
        SetBelow(EncodingCandidate.Gbk, EncodingCandidate.Gb2312);
        SetBelow(EncodingCandidate.Gb18030, EncodingCandidate.Gb2312);

        // Chromium lowers Big5 itself in place of its Windows variant.
        SetBelow(EncodingCandidate.Big5, EncodingCandidate.Big5);
        SetBelow(EncodingCandidate.Big5Hkscs, EncodingCandidate.Big5);
    }

    private void SetBelow(EncodingCandidate candidate, EncodingCandidate reference)
    {
        _scores.Set(candidate, _scores.GetScore(reference) - EncodingScores.FamilyDistance);
    }
}
