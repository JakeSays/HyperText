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

// Scores byte order marks, ASCII characters in UTF-16 or UTF-32, and the signatures of binary
// formats.
internal static class FirstBytesCheck
{
    private const int MinimumLength = 4;
    private const int StartBonus = 20 * EncodingScores.Doubling;
    private const int MarkBonus = 2 * StartBonus;
    private const int Utf16MarkBonus = 3 * StartBonus;
    private const int BinaryBonus = 12 * StartBonus;
    private const int WeakBinaryBonus = 4 * StartBonus;
    private const int MissingEvidencePenalty = 8 * EncodingScores.PairPenalty;

    // The result is the encoding of the byte order mark, or null if there is none.
    public static EncodingCandidate? Run(ReadOnlySpan<byte> text, EncodingScores scores)
    {
        if (text.Length < MinimumLength)
        {
            return null;
        }

        var mark = FindMark(text);
        if (mark is not null)
        {
            RaiseMarked(mark.Value, scores);
        }
        else if (!CheckUnicode(text, scores))
        {
            scores.Raise(EncodingCandidate.Binary, GetBinaryBonus(text));
        }

        LowerUnlikely(scores);
        return mark;
    }

    public static bool IsPrintableAscii(byte value)
    {
        return value is >= (byte)' ' and < 0x7F or (byte)'\t' or (byte)'\n' or (byte)'\r';
    }

    private static EncodingCandidate? FindMark(ReadOnlySpan<byte> text)
    {
        return text switch
        {
            [0xEF, 0xBB, 0xBF, ..] => EncodingCandidate.Utf8,
            [0x00, 0x00, 0xFE, 0xFF, ..] => EncodingCandidate.Utf32BigEndian,
            [0xFF, 0xFE, 0x00, 0x00, ..] => EncodingCandidate.Utf32LittleEndian,
            [0xFE, 0xFF, ..] => EncodingCandidate.Utf16BigEndian,
            [0xFF, 0xFE, ..] => EncodingCandidate.Utf16LittleEndian,
            _ => null,
        };
    }

    private static void RaiseMarked(EncodingCandidate mark, EncodingScores scores)
    {
        var bonus = mark is EncodingCandidate.Utf16BigEndian or EncodingCandidate.Utf16LittleEndian
            ? Utf16MarkBonus
            : MarkBonus;
        scores.Raise(mark, bonus);
        if (mark is EncodingCandidate.Utf8)
        {
            scores.Raise(EncodingCandidate.DoubleUtf8, bonus);
        }
    }

    // The result is false if the bytes say nothing about UTF-16 and UTF-32.
    private static bool CheckUnicode(ReadOnlySpan<byte> text, EncodingScores scores)
    {
        switch (text)
        {
            case [0, 0, 0, var last, ..] when IsPrintableAscii(last):
                scores.Raise(EncodingCandidate.Utf32BigEndian, StartBonus);
                scores.Lower(EncodingCandidate.Utf32LittleEndian, EncodingScores.PairPenalty);
                return true;
            case [var first, 0, 0, 0, ..] when IsPrintableAscii(first):
                scores.Raise(EncodingCandidate.Utf32LittleEndian, StartBonus);
                scores.Lower(EncodingCandidate.Utf32BigEndian, EncodingScores.PairPenalty);
                return true;
            case [0, var second, ..] when IsPrintableAscii(second):
                scores.Raise(EncodingCandidate.Utf16BigEndian, StartBonus);
                return true;
            case [var first, 0, ..] when IsPrintableAscii(first):
                scores.Raise(EncodingCandidate.Utf16LittleEndian, StartBonus);
                return true;
            case [0, 0, 0, 0, ..] or [0xFF, 0xFF, 0xFF, 0xFF, ..]:
                scores.LowerUtf16And32(EncodingScores.PairPenalty);
                return true;
            case [0, 0, ..] or [0xFF, 0xFF, ..]:
                scores.LowerUtf16(EncodingScores.PairPenalty);
                return true;
            default:
                return false;
        }
    }

    private static int GetBinaryBonus(ReadOnlySpan<byte> text)
    {
        switch (text)
        {
            // JPEG, PNG and GIF
            case [0xFF, 0xD8, 0xFF, ..] or [0x89, (byte)'P', (byte)'N', (byte)'G', ..] or [(byte)'G', (byte)'I', (byte)'F', (byte)'8', ..]:

            // ZIP, gzip and zlib
            case [(byte)'P', (byte)'K', 0x03, 0x04, ..] or [0x1F, 0x8B, 0x08, ..] or [0x78, 0xDA, ..]:

            // PDF
            case [(byte)'%', (byte)'P', (byte)'D', (byte)'F', ..]:

            // Flash. The correct signatures start with a capital letter, but Chromium looks for
            // these.
            case [(byte)'f' or (byte)'c', (byte)'S', (byte)'W', var version, ..] when (version & 0x1F) == 0:

            // ELF, TIFF and Final Cut Pro
            case [0x7F, (byte)'E', (byte)'L', (byte)'F', ..] or [(byte)'M', (byte)'M', 0x00, (byte)'*', ..] or [(byte)'*', 0x00, (byte)'M', (byte)'M', ..] or [0x01, (byte)'f', (byte)'c', (byte)'p', ..]:

            // ISIS cubes, FITS images and Photoshop
            case [(byte)'C', (byte)'C', (byte)'S', (byte)'D', ..] or [(byte)'S', (byte)'I', (byte)'M', (byte)'P', ..] or [(byte)'8', (byte)'B', (byte)'P', (byte)'S', ..]:
                return BinaryBonus;

            // The word processor Hangul
            case [(byte)'H', (byte)'W', (byte)'P', (byte)' ', ..]:
                return text.StartsWith("HWP Document File V"u8)
                    ? BinaryBonus
                    : WeakBinaryBonus;
            case [(byte)'P', (byte)'D', (byte)'S', (byte)'_', ..]:
                return text.StartsWith("PDS_VERSION_ID"u8)
                    ? BinaryBonus
                    : WeakBinaryBonus;
            default:
                return 0;
        }
    }

    // This prevents that UTF-16 and UTF-32 win for ASCII text that has a control character
    // somewhere.
    private static void LowerUnlikely(EncodingScores scores)
    {
        if (scores.GetScore(EncodingCandidate.Utf16BigEndian) <= 0 && scores.GetScore(EncodingCandidate.Utf16LittleEndian) <= 0)
        {
            scores.LowerUtf16(MissingEvidencePenalty);

            // Chromium does this twice, because an old code for the same encoding still exists.
            scores.Lower(EncodingCandidate.Utf16LittleEndian, MissingEvidencePenalty);
        }

        if (scores.GetScore(EncodingCandidate.Utf32BigEndian) <= 0 && scores.GetScore(EncodingCandidate.Utf32LittleEndian) <= 0)
        {
            scores.LowerUtf32(MissingEvidencePenalty);
        }

        // These only occur if data was damaged, and then UTF-8 is the better result.
        scores.Lower(EncodingCandidate.DoubleUtf8, MissingEvidencePenalty);
        scores.Lower(EncodingCandidate.MixedUtf8, MissingEvidencePenalty);
    }
}
