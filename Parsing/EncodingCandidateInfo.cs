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

// What the detector knows about an encoding, and how it relates to others.
internal sealed class EncodingCandidateInfo
{
    // In the order of the candidates.
    private static readonly EncodingCandidateInfo[] Entries =
    [
        new(EncodingCandidate.Ascii, EncodingCandidate.Iso88591, CandidateLevel.Undesired, CandidateTraits.None, CharacterEncoding.Windows1252),
        new(EncodingCandidate.Iso88591, EncodingCandidate.Iso88591, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Windows1252),
        new(EncodingCandidate.Utf8, EncodingCandidate.Utf8, CandidateLevel.Basic, CandidateTraits.Utf8, CharacterEncoding.Utf8),
        new(EncodingCandidate.Gb2312, EncodingCandidate.Gb2312, CandidateLevel.Basic, CandidateTraits.TwoByte, CharacterEncoding.Gbk),
        new(EncodingCandidate.Windows1252, EncodingCandidate.Iso88591, CandidateLevel.Extended, CandidateTraits.HighAccents, CharacterEncoding.Windows1252),
        new(EncodingCandidate.EucKr, EncodingCandidate.EucKr, CandidateLevel.Basic, CandidateTraits.TwoByte, CharacterEncoding.EucKr),
        new(EncodingCandidate.ShiftJis, EncodingCandidate.ShiftJis, CandidateLevel.Basic, CandidateTraits.TwoByte, CharacterEncoding.ShiftJis),
        new(EncodingCandidate.EucJp, EncodingCandidate.EucJp, CandidateLevel.Basic, CandidateTraits.TwoByte | CandidateTraits.EucJp, CharacterEncoding.EucJp),
        new(EncodingCandidate.Big5, EncodingCandidate.Big5, CandidateLevel.Basic, CandidateTraits.TwoByte, CharacterEncoding.Big5),
        new(EncodingCandidate.Iso88592, EncodingCandidate.Iso88592, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Iso88592),
        new(EncodingCandidate.Windows1251, EncodingCandidate.Windows1251, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Windows1251),
        new(EncodingCandidate.Windows1256, EncodingCandidate.Windows1256, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Windows1256),
        new(EncodingCandidate.Windows1250, EncodingCandidate.Windows1250, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Windows1250),
        new(EncodingCandidate.Iso88599, EncodingCandidate.Iso88599, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Windows1254),
        new(EncodingCandidate.Iso885911, EncodingCandidate.Iso885911, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Windows874),
        new(EncodingCandidate.Iso885915, EncodingCandidate.Iso88591, CandidateLevel.Extended, CandidateTraits.HighAccents, CharacterEncoding.Iso885915),
        new(EncodingCandidate.Windows1257, EncodingCandidate.Iso885913, CandidateLevel.Extended, CandidateTraits.HighAccents, CharacterEncoding.Windows1257),
        new(EncodingCandidate.Windows1255, EncodingCandidate.Windows1255, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Windows1255),
        new(EncodingCandidate.Koi8R, EncodingCandidate.Koi8R, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Koi8R),
        new(EncodingCandidate.Gbk, EncodingCandidate.Gb2312, CandidateLevel.Extended, CandidateTraits.TwoByte, CharacterEncoding.Gbk),
        new(EncodingCandidate.Iso88597, EncodingCandidate.Iso88597, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Iso88597),
        new(EncodingCandidate.Iso2022Jp, EncodingCandidate.Iso2022Jp, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Iso2022, CharacterEncoding.Iso2022Jp),
        new(EncodingCandidate.Windows1254, EncodingCandidate.Iso88599, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Windows1254),
        new(EncodingCandidate.Windows1253, EncodingCandidate.Windows1253, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Windows1253),
        new(EncodingCandidate.Windows932, EncodingCandidate.ShiftJis, CandidateLevel.Extended, CandidateTraits.TwoByte, CharacterEncoding.ShiftJis),
        new(EncodingCandidate.Iso88598, EncodingCandidate.Windows1255, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Iso88598),
        new(EncodingCandidate.Koi8U, EncodingCandidate.Koi8U, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Koi8U),
        new(EncodingCandidate.Iso88595, EncodingCandidate.Iso88595, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Iso88595),
        new(EncodingCandidate.Windows874, EncodingCandidate.Iso885911, CandidateLevel.Extended, CandidateTraits.HighAlphabet, CharacterEncoding.Windows874),
        new(EncodingCandidate.Iso885913, EncodingCandidate.Iso885913, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Iso885913),
        new(EncodingCandidate.Iso88594, EncodingCandidate.Iso88594, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Iso88594),
        new(EncodingCandidate.Macintosh, EncodingCandidate.Macintosh, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Macintosh),
        new(EncodingCandidate.Gb18030, EncodingCandidate.Gb2312, CandidateLevel.Extended, CandidateTraits.TwoByte, CharacterEncoding.Gb18030),
        new(EncodingCandidate.Ibm852, EncodingCandidate.Ibm852, CandidateLevel.Basic, CandidateTraits.None, null),
        new(EncodingCandidate.Iso88596, EncodingCandidate.Iso88596, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Iso88596),
        new(EncodingCandidate.Big5Hkscs, EncodingCandidate.Big5, CandidateLevel.Extended, CandidateTraits.TwoByte, CharacterEncoding.Big5),
        new(EncodingCandidate.Ibm866, EncodingCandidate.Ibm866, CandidateLevel.Basic, CandidateTraits.HighAlphabet, CharacterEncoding.Ibm866),
        new(EncodingCandidate.Utf16BigEndian, EncodingCandidate.Utf16BigEndian, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Utf16Or32, null),
        new(EncodingCandidate.Iso88593, EncodingCandidate.Iso88593, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Iso88593),
        new(EncodingCandidate.Utf16LittleEndian, EncodingCandidate.Utf16LittleEndian, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Utf16Or32, null),
        new(EncodingCandidate.HzGb2312, EncodingCandidate.HzGb2312, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Hz, null),
        new(EncodingCandidate.Csn369103, EncodingCandidate.Iso88592, CandidateLevel.Extended, CandidateTraits.None, null),
        new(EncodingCandidate.Iso2022Kr, EncodingCandidate.Iso2022Kr, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Iso2022, null),
        new(EncodingCandidate.Iso885910, EncodingCandidate.Iso885910, CandidateLevel.Basic, CandidateTraits.HighAccents, CharacterEncoding.Iso885910),
        new(EncodingCandidate.Utf7, EncodingCandidate.Utf7, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Utf7, null),
        new(EncodingCandidate.Iso2022Cn, EncodingCandidate.Iso2022Kr, CandidateLevel.Extended, CandidateTraits.SevenBit | CandidateTraits.Iso2022, null),
        new(EncodingCandidate.Windows950, EncodingCandidate.Big5, CandidateLevel.Extended, CandidateTraits.TwoByte, CharacterEncoding.Big5),
        new(EncodingCandidate.Jagran, EncodingCandidate.Jagran, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.Bhaskar, EncodingCandidate.Bhaskar, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.Htchanakya, EncodingCandidate.Htchanakya, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.Tscii, EncodingCandidate.Tscii, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilMonolingual, EncodingCandidate.TamilMonolingual, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilBilingual, EncodingCandidate.TamilBilingual, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.EucTw, EncodingCandidate.EucTw, CandidateLevel.Basic, CandidateTraits.TwoByte, null),
        new(EncodingCandidate.EucDec, EncodingCandidate.EucTw, CandidateLevel.Undesired, CandidateTraits.TwoByte, null),
        new(EncodingCandidate.Cns, EncodingCandidate.EucTw, CandidateLevel.Undesired, CandidateTraits.TwoByte, null),
        new(EncodingCandidate.Utf32BigEndian, EncodingCandidate.Utf32BigEndian, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Utf16Or32, null),
        new(EncodingCandidate.Utf32LittleEndian, EncodingCandidate.Utf32LittleEndian, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Utf16Or32, null),
        new(EncodingCandidate.Binary, EncodingCandidate.Binary, CandidateLevel.Basic, CandidateTraits.SevenBit | CandidateTraits.Binary, null),
        new(EncodingCandidate.DoubleUtf8, EncodingCandidate.DoubleUtf8, CandidateLevel.Double, CandidateTraits.HighAccents | CandidateTraits.Utf8 | CandidateTraits.DoubleUtf8, null),
        new(EncodingCandidate.TamilElango, EncodingCandidate.TamilElango, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilBarani, EncodingCandidate.TamilBarani, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilShree, EncodingCandidate.TamilShree, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilTboomis, EncodingCandidate.TamilTboomis, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilTmNews, EncodingCandidate.TamilTmNews, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.TamilWebTamil, EncodingCandidate.TamilWebTamil, CandidateLevel.Basic, CandidateTraits.HighAlphabet | CandidateTraits.Indic, null),
        new(EncodingCandidate.MixedUtf8, EncodingCandidate.DoubleUtf8, CandidateLevel.Double, CandidateTraits.HighAccents | CandidateTraits.Utf8 | CandidateTraits.DoubleUtf8, null),
    ];

    public static int Count => Entries.Length;

    public EncodingCandidate Candidate { get; }

    // The smallest encoding of the family. Members of a family do not compete with each other.
    public EncodingCandidate Base { get; }

    public CandidateLevel Level { get; }

    public CandidateTraits Traits { get; }

    // Null for an encoding that browsers do not support.
    public CharacterEncoding? Encoding { get; }

    private EncodingCandidateInfo(EncodingCandidate candidate, EncodingCandidate baseCandidate, CandidateLevel level, CandidateTraits traits, CharacterEncoding? encoding)
    {
        Candidate = candidate;
        Base = baseCandidate;
        Level = level;
        Traits = traits;
        Encoding = encoding;
    }

    public static EncodingCandidateInfo GetInfo(EncodingCandidate candidate)
    {
        return Entries[(int)candidate];
    }

    // The result is null for the few encodings that the detector does not know.
    public static EncodingCandidate? Find(CharacterEncoding encoding)
    {
        return Enum.TryParse<EncodingCandidate>(encoding.ToString(), out var candidate)
            ? candidate
            : null;
    }

    public static bool AreRelated(EncodingCandidate first, EncodingCandidate second)
    {
        return GetInfo(first).Base == GetInfo(second).Base;
    }

    // Whether both can be the right result for a text. Null stands for an unknown encoding, which
    // excludes nothing.
    public static bool AreCompatible(EncodingCandidate? first, EncodingCandidate? second)
    {
        if (first is null or EncodingCandidate.Ascii || second is null or EncodingCandidate.Ascii)
        {
            return true;
        }

        return AreRelated(first.Value, second.Value)
            || IsReadableAs(first.Value, second.Value)
            || IsReadableAs(second.Value, first.Value);
    }

    // Returns the larger one of two compatible encodings.
    public static EncodingCandidate? GetLarger(EncodingCandidate? first, EncodingCandidate? second)
    {
        return GetLevel(first) >= GetLevel(second)
            ? first
            : second;
    }

    private static CandidateLevel GetLevel(EncodingCandidate? candidate)
    {
        return candidate is null
            ? CandidateLevel.Undesired
            : GetInfo(candidate.Value).Level;
    }

    private static bool IsReadableAs(EncodingCandidate first, EncodingCandidate second)
    {
        return GetInfo(first).Base is EncodingCandidate.DoubleUtf8 && GetInfo(second).Base is EncodingCandidate.Utf8 or EncodingCandidate.Iso88591;
    }
}
