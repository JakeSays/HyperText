// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The properties of lines and their text.
internal sealed partial class CssValueReader
{
    public CssValue? ReadLineHeight()
    {
        return ReadKeyword(CssValueKeyword.Normal)
            ?? ReadNumber(CssNumberRange.NonNegative)
            ?? ReadLengthOrPercentage(CssNumberRange.NonNegative);
    }

    // The space between letters or words.
    private CssValue? ReadSpacing()
    {
        return ReadKeyword(CssValueKeyword.Normal) ?? ReadLengthOrPercentage(CssNumberRange.All, true);
    }

    private CssValue? ReadTabSize()
    {
        return ReadNumber(CssNumberRange.NonNegative) ?? ReadLength(CssNumberRange.NonNegative);
    }

    private CssValue? ReadTextIndent()
    {
        CssValue? length = null;
        CssKeywordValue? hanging = null;
        CssKeywordValue? eachLine = null;
        bool hasNew;
        do
        {
            var count = CountParts();
            length ??= ReadLengthOrPercentage(CssNumberRange.All, true);
            hanging ??= ReadKeyword(CssValueKeyword.Hanging);
            eachLine ??= ReadKeyword(CssValueKeyword.EachLine);
            hasNew = CountParts() > count;
        }
        while (hasNew);

        if (length is null || (hanging is null && eachLine is null))
        {
            return hanging is null && eachLine is null
                ? length
                : null;
        }

        return CreateSpaceList(length, hanging, eachLine);

        int CountParts()
        {
            var lengthCount = length is null
                ? 0
                : 1;
            var hangingCount = hanging is null
                ? 0
                : 1;
            var eachLineCount = eachLine is null
                ? 0
                : 1;
            return lengthCount + hangingCount + eachLineCount;
        }
    }

    private CssValue? ReadTextOverflow()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Clip, CssValueKeyword.Ellipsis) ?? ReadString();
    }

    private CssValue? ReadTextShadow()
    {
        return ReadShadow(false);
    }

    private CssValue? ReadTextTransform()
    {
        return ReadKeyword(
            CssValueKeyword.None,
            CssValueKeyword.Capitalize,
            CssValueKeyword.Uppercase,
            CssValueKeyword.Lowercase,
            CssValueKeyword.MathAuto);
    }

    private CssValue? ReadTextSizeAdjust()
    {
        return ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.None) ?? ReadPercentage(CssNumberRange.NonNegative);
    }

    // The word "distribute" is an old name.
    private CssValue? ReadTextJustify()
    {
        var keyword = ReadKeyword(
            CssValueKeyword.Auto,
            CssValueKeyword.None,
            CssValueKeyword.InterWord,
            CssValueKeyword.InterCharacter,
            CssValueKeyword.Distribute);
        return keyword is { Keyword: CssValueKeyword.Distribute }
            ? CssKeywordValue.Create(CssValueKeyword.InterCharacter)
            : keyword;
    }

    // The lines can be in any order in the source, but not in the value.
    private CssValue? ReadTextDecorationLine()
    {
        var single = ReadKeyword(CssValueKeyword.None, CssValueKeyword.SpellingError, CssValueKeyword.GrammarError);
        if (single is not null)
        {
            return single;
        }

        ImmutableArray<CssValueKeyword> lines =
            [CssValueKeyword.Underline, CssValueKeyword.Overline, CssValueKeyword.LineThrough, CssValueKeyword.Blink];
        var values = new CssValue?[lines.Length];
        while (PeekKeyword() is { } keyword)
        {
            var index = lines.IndexOf(keyword);
            if (index < 0 || values[index] is not null)
            {
                break;
            }

            values[index] = ReadKeyword(keyword);
        }

        return CreateSpaceList(values);
    }

    private CssValue? ReadTextDecorationThickness()
    {
        return ReadKeyword(CssValueKeyword.FromFont, CssValueKeyword.Auto) ?? ReadLengthOrPercentage(CssNumberRange.All);
    }

    private CssValue? ReadTextDecorationInset()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        if (ReadLengthOrPercentage(CssNumberRange.All) is not { } start)
        {
            return null;
        }

        var end = ReadLengthOrPercentage(CssNumberRange.All) ?? start;
        return new CssPairValue(start, end);
    }

    private CssValue? ReadTextUnderlineOffset()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadLengthOrPercentage(CssNumberRange.All);
    }

    private CssValue? ReadTextUnderlinePosition()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        var line = ReadKeyword(CssValueKeyword.FromFont, CssValueKeyword.Under);
        var side = ReadKeyword(CssValueKeyword.Left, CssValueKeyword.Right);
        line ??= ReadKeyword(CssValueKeyword.FromFont, CssValueKeyword.Under);
        return CreateSpaceList(line, side);
    }

    private CssValue? ReadTextEmphasisPosition()
    {
        var side = ReadKeyword(CssValueKeyword.Left, CssValueKeyword.Right);
        var line = ReadKeyword(CssValueKeyword.Over, CssValueKeyword.Under);
        side ??= ReadKeyword(CssValueKeyword.Left, CssValueKeyword.Right);
        return line is null
            ? null
            : CreateSpaceList(line, side);
    }

    private CssValue? ReadTextEmphasisStyle()
    {
        var simple = (CssValue?)ReadKeyword(CssValueKeyword.None) ?? ReadString();
        if (simple is not null)
        {
            return simple;
        }

        var fill = ReadKeyword(CssValueKeyword.Filled, CssValueKeyword.Open);
        var shape = ReadKeyword(
            CssValueKeyword.Dot,
            CssValueKeyword.Circle,
            CssValueKeyword.DoubleCircle,
            CssValueKeyword.Triangle,
            CssValueKeyword.Sesame);
        fill ??= ReadKeyword(CssValueKeyword.Filled, CssValueKeyword.Open);
        return CreateSpaceList(fill, shape);
    }

    private CssValue? ReadVerticalAlign()
    {
        return ReadKeyword(
            CssValueKeyword.Baseline,
            CssValueKeyword.Middle,
            CssValueKeyword.Sub,
            CssValueKeyword.Super,
            CssValueKeyword.TextTop,
            CssValueKeyword.TextBottom,
            CssValueKeyword.Top,
            CssValueKeyword.Bottom,
            CssValueKeyword.WebkitBaselineMiddle) ?? ReadLengthOrPercentage(CssNumberRange.All, true);
    }

    private CssValue? ReadLineClamp()
    {
        return ReadKeyword(CssValueKeyword.None) ?? ReadPositiveInteger();
    }

    private CssValue? ReadAutoOrString()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Auto) ?? ReadString();
    }

    // The smallest numbers of letters in a word, before a break in it and after the break
    private CssValue? ReadHyphenateLimitChars()
    {
        const int MaximumCount = 3;
        var values = ImmutableArray.CreateBuilder<CssValue>(MaximumCount);
        while (values.Count < MaximumCount && (ReadKeyword(CssValueKeyword.Auto) ?? ReadPositiveInteger()) is { } value)
        {
            values.Add(value);
        }

        return CreateSpaceList([.. values]);
    }

    // The height of a large letter in lines, and the number of lines that make room for the letter.
    private CssValue? ReadInitialLetter()
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        var direction = ReadKeyword(CssValueKeyword.Drop, CssValueKeyword.Raise);
        if (ReadNumber(CssNumberRange.NonNegative) is not { } size || size is CssNumericValue { Number: < 1 })
        {
            return null;
        }

        if (direction is not null)
        {
            return CreateSpaceList(size, direction);
        }

        return CreateSpaceList(size, ReadKeyword(CssValueKeyword.Drop, CssValueKeyword.Raise) ?? ReadPositiveInteger());
    }

    // The word "none" is an old name.
    private CssValue? ReadRubyOverhang()
    {
        return SkipKeyword(CssValueKeyword.None)
            ? CssKeywordValue.Create(CssValueKeyword.Spaces)
            : ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.Spaces);
    }

    // The upper and the lower edge of the text. If both have the same name, one word is enough.
    public CssValue? ReadTextBoxEdge()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        var start = _stream.Position;
        if (ReadKeyword(CssValueKeyword.Text, CssValueKeyword.Cap, CssValueKeyword.Ex) is not { } over)
        {
            return null;
        }

        var under = ReadKeyword(CssValueKeyword.Text, CssValueKeyword.Alphabetic);
        if (over.Keyword is CssValueKeyword.Text)
        {
            return under is { Keyword: CssValueKeyword.Alphabetic }
                ? CreateSpaceList(over, under)
                : over;
        }

        if (under is not null)
        {
            return CreateSpaceList(over, under);
        }

        _stream.Restore(start);
        return null;
    }

    // Whether text grows or shrinks to the width of its box, and by how much at most.
    private CssValue? ReadTextFit()
    {
        return ReadKeyword(CssValueKeyword.None, CssValueKeyword.Grow, CssValueKeyword.Shrink) is { } type
            ? CreateSpaceList(
                type,
                ReadKeyword(CssValueKeyword.Consistent, CssValueKeyword.PerLine, CssValueKeyword.PerLineAll),
                ReadPercentage(CssNumberRange.NonNegative))
            : null;
    }

    // How deep a formula is inside of others, which makes its text smaller.
    private CssValue? ReadMathDepth()
    {
        return PeekFunction() is CssValueKeyword.Add
            ? ReadFunction(ReadIncrease)
            : ReadKeyword(CssValueKeyword.AutoAdd) ?? ReadInteger();

        CssFunctionValue? ReadIncrease()
        {
            return ReadInteger() is { } increase
                ? new CssFunctionValue(CssValueKeyword.Add, [increase])
                : null;
        }
    }

    // Creates a list of all parts that exist. A single part does not need a list.
    private static CssValue? CreateSpaceList(params ReadOnlySpan<CssValue?> parts)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>(parts.Length);
        foreach (var part in parts)
        {
            if (part is not null)
            {
                values.Add(part);
            }
        }

        return values.Count switch
        {
            0 => null,
            1 => values[0],
            _ => new CssListValue(CssListSeparator.Space, values.DrainToImmutable()),
        };
    }
}
