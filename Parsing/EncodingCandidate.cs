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

// The encodings that the detector compares, from the most to the least frequent. The order is that
// of the files in EncodingStatistics, and decides between two encodings with the same score. The
// encodings that also exist in CharacterEncoding have the same identifiers.
internal enum EncodingCandidate
{
    Ascii,
    Iso88591,
    Utf8,
    Gb2312,
    Windows1252,
    EucKr,
    ShiftJis,
    EucJp,
    Big5,
    Iso88592,
    Windows1251,
    Windows1256,
    Windows1250,
    Iso88599,
    Iso885911,
    Iso885915,
    Windows1257,
    Windows1255,
    Koi8R,
    Gbk,
    Iso88597,
    Iso2022Jp,
    Windows1254,
    Windows1253,
    Windows932,
    Iso88598,
    Koi8U,
    Iso88595,
    Windows874,
    Iso885913,
    Iso88594,
    Macintosh,
    Gb18030,
    Ibm852,
    Iso88596,
    Big5Hkscs,
    Ibm866,
    Utf16BigEndian,
    Iso88593,
    Utf16LittleEndian,
    HzGb2312,
    Csn369103,
    Iso2022Kr,
    Iso885910,
    Utf7,
    Iso2022Cn,
    Windows950,
    Jagran,
    Bhaskar,
    Htchanakya,
    Tscii,
    TamilMonolingual,
    TamilBilingual,
    EucTw,
    EucDec,
    Cns,
    Utf32BigEndian,
    Utf32LittleEndian,

    // Not text at all.
    Binary,

    // Text that was converted to UTF-8 twice.
    DoubleUtf8,
    TamilElango,
    TamilBarani,
    TamilShree,
    TamilTboomis,
    TamilTmNews,
    TamilWebTamil,

    // A mixture of UTF-8 and windows-1252.
    MixedUtf8,
}
