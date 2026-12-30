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

// Scores ISO-2022-JP, ISO-2022-KR and ISO-2022-CN by their escape sequences.
internal sealed class Iso2022SequenceCheck
{
    private const byte Escape = 0x1B;
    private const byte ShiftOut = 0x0E;
    private const byte ShiftIn = 0x0F;
    private const int EscapeSequenceLength = 4;

    // For a shift before the first escape sequence.
    private const int WrongShiftPenalty = 4 * EncodingScores.PairPenalty;

    private ShiftState _state;

    public void Run(BytePairList pairs, EncodingScores scores)
    {
        foreach (var pair in pairs.New)
        {
            Check(pair, scores);
        }

        if (_state is ShiftState.None)
        {
            scores.RemoveBonus(EncodingCandidate.Iso2022Cn);
            scores.RemoveBonus(EncodingCandidate.Iso2022Kr);
            scores.RemoveBonus(EncodingCandidate.Iso2022Jp);
        }
    }

    // Decides between the three encodings at the end of the text that contains the pairs.
    public static void RunFinal(ReadOnlySpan<byte> text, BytePairList pairs, EncodingScores scores)
    {
        if (pairs.Count == 0 || pairs[0].First is not Escape || pairs[0].Second is not (byte)'$')
        {
            return;
        }

        if (pairs[0].Offset >= text.Length - (EscapeSequenceLength - 1))
        {
            LowerAll(scores, EncodingScores.PairPenalty);
            return;
        }

        switch (text.Slice(pairs[0].Offset, EscapeSequenceLength))
        {
            case [_, _, (byte)')', (byte)'C']:
                scores.Raise(EncodingCandidate.Iso2022Kr, EncodingScores.PairBonus);
                scores.Lower(EncodingCandidate.Iso2022Cn, EncodingScores.PairPenalty);
                scores.Lower(EncodingCandidate.Iso2022Jp, EncodingScores.PairPenalty);
                break;
            case [_, _, (byte)')', (byte)'A' or (byte)'G']:
                scores.Raise(EncodingCandidate.Iso2022Cn, EncodingScores.PairBonus);
                scores.Lower(EncodingCandidate.Iso2022Kr, EncodingScores.PairPenalty);
                scores.Lower(EncodingCandidate.Iso2022Jp, EncodingScores.PairPenalty);
                break;
            case [_, _, (byte)'@' or (byte)'B', _]:
                scores.Raise(EncodingCandidate.Iso2022Jp, EncodingScores.PairBonus);
                scores.Lower(EncodingCandidate.Iso2022Cn, EncodingScores.PairPenalty);
                scores.Lower(EncodingCandidate.Iso2022Kr, EncodingScores.PairPenalty);
                break;
        }
    }

    private void Check(BytePair pair, EncodingScores scores)
    {
        switch (pair.First)
        {
            case Escape:
                CheckEscape(pair.Second, scores);
                break;
            case ShiftOut:
                scores.Lower(EncodingCandidate.Iso2022Jp, EncodingScores.PairPenalty);
                CheckShift(ShiftState.TwoBytes, scores);
                break;
            case ShiftIn:
                scores.Lower(EncodingCandidate.Iso2022Jp, EncodingScores.PairPenalty);
                CheckShiftIn(scores);
                break;
            case (byte)'\t' or (byte)'\n' or (byte)'\f' or (byte)'\r':
                break;
            case < (byte)' ' or >= 0x80:
                LowerAll(scores, EncodingScores.PairPenalty);
                break;
        }
    }

    private void CheckEscape(byte second, EncodingScores scores)
    {
        switch (second)
        {
            case (byte)'$':
                _state = ShiftState.TwoBytes;
                break;
            case (byte)'(':
                if (_state is ShiftState.TwoBytes)
                {
                    scores.Raise(EncodingCandidate.Iso2022Jp, EncodingScores.GentlePairBonus);
                }
                else if (_state is ShiftState.OneByte)
                {
                    scores.Lower(EncodingCandidate.Iso2022Jp, EncodingScores.GentlePairPenalty);
                }

                _state = ShiftState.OneByte;
                break;
            default:
                LowerAll(scores, EncodingScores.PairPenalty);
                _state = ShiftState.Error;
                break;
        }
    }

    private void CheckShiftIn(EncodingScores scores)
    {
        if (_state is ShiftState.TwoBytes)
        {
            scores.Raise(EncodingCandidate.Iso2022Cn, EncodingScores.GentlePairBonus);
            scores.Raise(EncodingCandidate.Iso2022Kr, EncodingScores.GentlePairBonus);
        }
        else if (_state is ShiftState.OneByte)
        {
            scores.Lower(EncodingCandidate.Iso2022Cn, EncodingScores.GentlePairPenalty);
            scores.Lower(EncodingCandidate.Iso2022Kr, EncodingScores.GentlePairPenalty);
        }

        CheckShift(ShiftState.OneByte, scores);
    }

    private void CheckShift(ShiftState newState, EncodingScores scores)
    {
        if (_state is ShiftState.None)
        {
            scores.Lower(EncodingCandidate.Iso2022Cn, WrongShiftPenalty);
            scores.Lower(EncodingCandidate.Iso2022Kr, WrongShiftPenalty);
            _state = ShiftState.Error;
            return;
        }

        _state = newState;
    }

    private static void LowerAll(EncodingScores scores, int points)
    {
        scores.Lower(EncodingCandidate.Iso2022Jp, points);
        scores.Lower(EncodingCandidate.Iso2022Cn, points);
        scores.Lower(EncodingCandidate.Iso2022Kr, points);
    }
}
