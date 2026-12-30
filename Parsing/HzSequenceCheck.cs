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

// Scores HZ-GB-2312, which puts Chinese text between "~{" and "~}".
internal sealed class HzSequenceCheck
{
    private ShiftState _state;

    public static void CheckPair(byte second, EncodingScores scores)
    {
        switch (second)
        {
            case (byte)'{' or (byte)'}':
                scores.Raise(EncodingCandidate.HzGb2312, EncodingScores.PairBonus);
                break;

            // An escaped tilde, and the end of a line.
            case (byte)'~' or (byte)'\n':
                break;
            default:
                scores.Lower(EncodingCandidate.HzGb2312, EncodingScores.PairPenalty);
                break;
        }
    }

    public void Run(BytePairList pairs, EncodingScores scores)
    {
        foreach (var pair in pairs.New)
        {
            if (pair.First is not (byte)'~')
            {
                continue;
            }

            switch (pair.Second)
            {
                case (byte)'{':
                    _state = ShiftState.TwoBytes;
                    break;
                case (byte)'}':
                    CheckEnd(scores);
                    break;
            }
        }

        if (_state is ShiftState.None)
        {
            scores.RemoveBonus(EncodingCandidate.HzGb2312);
        }
    }

    private void CheckEnd(EncodingScores scores)
    {
        if (_state is ShiftState.TwoBytes)
        {
            scores.Raise(EncodingCandidate.HzGb2312, EncodingScores.GentlePairBonus);
        }
        else if (_state is ShiftState.OneByte)
        {
            scores.Lower(EncodingCandidate.HzGb2312, EncodingScores.GentlePairPenalty);
        }

        _state = ShiftState.OneByte;
    }
}
