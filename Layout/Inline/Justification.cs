// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Std.Html.Css;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Inline;

// Distributes the free space of a line between its words, for "text-align: justify".
internal sealed class Justification
{
    private const int AdvancePerPart = ShapedText.AdvancePartsPerPixel / LayoutUnit.PartsPerPixel;

    // The scripts with connected letters
    private static readonly int[] CursiveRanges =
    [
        0x0600, 0x06FF,
        0x0700, 0x074F,
        0x0750, 0x077F,
        0x07C0, 0x07FF,
        0x0840, 0x085F,
        0x0860, 0x086F,
        0x0870, 0x08FF,
        0x1800, 0x18AF,
        0xA840, 0xA87F,
        0xFB50, 0xFDFF,
        0xFE70, 0xFEFE,
        0x10D00, 0x10D3F,
        0x11660, 0x1167F,
        0x1EE00, 0x1EEFF,
    ];

    private static readonly Lazy<CharacterRanges> Ideographs = new(() => CharacterRanges.Load(typeof(Justification).Assembly, "Ideographs.txt"));

    private readonly string _text;
    private long _freeSpace;
    private int _count;
    private int _sharedSpace;
    private CharacterKind _previousKind;

    // Whether a place for additional space already is before the next character. This also is the case at the start.
    private bool _isAfterPlace = true;

    private Justification(string text, LayoutUnit freeSpace)
    {
        _text = text;
        _freeSpace = (long)freeSpace.RawValue * AdvancePerPart;
    }

    // Widens the parts of the line. Returns false if the line lacks a place for additional space.
    public static bool Justify(LineInfo line, string text, LayoutUnit freeSpace)
    {
        if (line.IsEmpty || freeSpace <= LayoutUnit.Zero || line.JustifiedEnd == line.Start.Text)
        {
            return false;
        }

        var justification = new Justification(text, freeSpace);
        justification.CountPlaces(line);
        if (justification._count == 0)
        {
            return false;
        }

        justification.Apply(line.Parts, line.JustifiedEnd);
        return true;
    }

    private static CharacterKind FindKind(int character)
    {
        if (character == InlineItemsBuilder.ObjectReplacement)
        {
            return CharacterKind.Atomic;
        }

        for (var i = 0; i < CursiveRanges.Length && character >= CursiveRanges[i]; i += 2)
        {
            if (character <= CursiveRanges[i + 1])
            {
                return CharacterKind.Cursive;
            }
        }

        return CharacterKind.Normal;
    }

    private static bool IsInvisible(int character)
    {
        return character is
            0x00AD or 0x034F or 0x061C or 0x115F or 0x1160 or 0x17B4 or 0x17B5 or
            (>= 0x180B and <= 0x180F) or
            (>= 0x200B and <= 0x200F) or
            (>= 0x202A and <= 0x202E) or
            (>= 0x2060 and <= 0x206F) or
            0x3164 or
            (>= 0xFE00 and <= 0xFE0F) or
            0xFEFF or 0xFFA0 or
            (>= 0xFFF0 and <= 0xFFF8) or
            (>= 0x1BCA0 and <= 0x1BCA3) or
            (>= 0x1D173 and <= 0x1D17A) or
            (>= 0xE0000 and <= 0xE0FFF);
    }

    private void CountPlaces(LineInfo line)
    {
        var parts = line.Parts;
        var hyphen = parts[^1].Hyphen;
        if (line.IsRightToLeft)
        {
            if (hyphen is not null)
            {
                CountPlaces(parts[^1].Item.Style.Text.TextJustify, hyphen.Text, true);
            }

            for (var i = parts.Count - 1; i >= 0; i--)
            {
                CountPlaces(parts[i], line.JustifiedEnd, true);
            }
        }
        else
        {
            foreach (var part in parts)
            {
                CountPlaces(part, line.JustifiedEnd, false);
            }

            if (hyphen is not null)
            {
                CountPlaces(parts[^1].Item.Style.Text.TextJustify, hyphen.Text, false);
            }
        }

        // The place at the end of the line does not count.
        if (_isAfterPlace && _count > 0)
        {
            _count--;
        }

        if (_count > 0)
        {
            _sharedSpace = (int)(_freeSpace / _count);
        }

        _isAfterPlace = true;
        _previousKind = CharacterKind.Normal;
    }

    private void CountPlaces(LinePart part, int end, bool isRightToLeft)
    {
        if (part.Start >= end || part.HasOnlyHangingSpaces)
        {
            return;
        }

        var method = part.Item.Style.Text.TextJustify;
        if (part.Shape is not null)
        {
            CountPlaces(method, _text.AsSpan()[part.Start..Math.Min(part.End, end)], isRightToLeft);
        }
        else if (part.Item.Kind is InlineItemKind.Atomic)
        {
            CountPlaces(method, InlineItemsBuilder.ObjectReplacement);
        }
    }

    private void CountPlaces(CssValueKeyword method, ReadOnlySpan<char> text, bool isRightToLeft)
    {
        if (!isRightToLeft)
        {
            while (!text.IsEmpty)
            {
                CountPlaces(method, ReadCharacter(text));
                text = text[StringInfo.GetNextTextElementLength(text)..];
            }

            return;
        }

        var starts = new List<int>();
        for (var i = 0; i < text.Length; i += StringInfo.GetNextTextElementLength(text[i..]))
        {
            starts.Add(i);
        }

        for (var i = starts.Count - 1; i >= 0; i--)
        {
            CountPlaces(method, ReadCharacter(text[starts[i]..]));
        }
    }

    private void CountPlaces(CssValueKeyword method, int character)
    {
        var places = FindPlaces(method, character);
        _count += places.Before;
        _count += places.After;
    }

    private static int ReadCharacter(ReadOnlySpan<char> text)
    {
        Rune.DecodeFromUtf16(text, out var rune, out _);
        return rune.Value;
    }

    // Tells for a character whether space can be before and after it. Both numbers are zero or one.
    private GlyphSpacing FindPlaces(CssValueKeyword method, int character)
    {
        if (IsInvisible(character))
        {
            return default;
        }

        var kind = FindKind(character);
        var previousKind = _previousKind;
        _previousKind = kind;
        var wasAfterPlace = _isAfterPlace;
        var isSpace = character is ' ' or '\t' or '\n' or '\u00A0';
        switch (method)
        {
            case CssValueKeyword.None:
                _isAfterPlace = false;
                return default;
            case CssValueKeyword.InterCharacter:
            case CssValueKeyword.Distribute:
                if (kind is not CharacterKind.Normal)
                {
                    _isAfterPlace = false;
                    return !wasAfterPlace && previousKind != kind
                        ? new GlyphSpacing(1, 0)
                        : default;
                }

                break;
            case CssValueKeyword.InterWord:
                _isAfterPlace = isSpace;
                return isSpace
                    ? new GlyphSpacing(0, 1)
                    : default;
            case CssValueKeyword.Auto:
                if (isSpace)
                {
                    _isAfterPlace = true;
                    return new GlyphSpacing(0, 1);
                }

                if (!Ideographs.Value.Contains(character))
                {
                    _isAfterPlace = false;
                    return default;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(method), method, "The method is not defined.");
        }

        // Such a character has a place on both sides.
        _isAfterPlace = true;
        return wasAfterPlace
            ? new GlyphSpacing(0, 1)
            : new GlyphSpacing(1, 1);
    }

    private void Apply(List<LinePart> parts, int end)
    {
        foreach (var part in parts)
        {
            if (part.HasOnlyHangingSpaces)
            {
                return;
            }

            var method = part.Item.Style.Text.TextJustify;
            if (part.Shape is { } shape)
            {
                part.Shape = shape.AddSpacing(GetSpacing);
                part.InlineSize = part.Shape.SnappedWidth;
                if (part.IsHyphenated)
                {
                    part.InlineSize += part.Hyphen!.InlineSize;
                }

                GlyphSpacing GetSpacing(int index, bool isCursive)
                {
                    return index < end
                        ? GetNextSpacing(method, ReadCharacter(_text.AsSpan(index)))
                        : default;
                }
            }
            else if (part.Item.Kind is InlineItemKind.Atomic)
            {
                var spacing = GetNextSpacing(method, InlineItemsBuilder.ObjectReplacement);
                part.SpacingBefore = LayoutUnit.FromRawValue(spacing.Before / AdvancePerPart);
                part.InlineSize += part.SpacingBefore + LayoutUnit.FromRawValue(spacing.After / AdvancePerPart);
            }
        }
    }

    private GlyphSpacing GetNextSpacing(CssValueKeyword method, int character)
    {
        if (_count == 0)
        {
            return default;
        }

        var places = FindPlaces(method, character);
        var before = places.Before > 0
            ? TakeShare()
            : 0;
        var after = places.After > 0 && _count > 0
            ? TakeShare()
            : 0;
        return new GlyphSpacing(before, after);
    }

    // The last place gets the rest, so that no space is lost through rounding.
    private int TakeShare()
    {
        _isAfterPlace = true;
        _count--;
        if (_count == 0)
        {
            return (int)_freeSpace;
        }

        _freeSpace -= _sharedSpace;
        return _sharedSpace;
    }

    private enum CharacterKind : byte
    {
        Normal,

        // A box in place of a character
        Atomic,

        // A letter that is connected with its neighbors
        Cursive,
    }
}
