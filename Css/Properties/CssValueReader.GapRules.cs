// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The lines between the columns and rows of a box. Each property has a list for one gap after the
// other.
internal sealed partial class CssValueReader
{
    // Reads "medium solid red" with the parts in any order. A part that is missing gets its usual
    // value.
    public bool ReadGapRule(out CssValue width, out CssValue style, out CssValue color)
    {
        CssValue? foundWidth = null;
        CssValue? foundStyle = null;
        CssValue? foundColor = null;
        var isRepeated = false;
        bool hasNew;
        do
        {
            hasNew = false;
            Read(ref foundWidth, ReadLineWidth);
            Read(ref foundStyle, ReadGapRuleStyle);
            Read(ref foundColor, ReadAnyColor);
        }
        while (hasNew && !isRepeated);

        width = foundWidth ?? CssKeywordValue.Create(CssValueKeyword.Medium);
        style = foundStyle ?? CssKeywordValue.Create(CssValueKeyword.None);
        color = foundColor ?? CssKeywordValue.Create(CssValueKeyword.Currentcolor);
        return !isRepeated && (foundWidth is not null || foundStyle is not null || foundColor is not null);

        void Read(ref CssValue? part, Func<CssValue?> readPart)
        {
            if (readPart() is not { } value)
            {
                return;
            }

            isRepeated |= part is not null;
            hasNew = true;
            part = value;
        }
    }

    // How often a function such as "repeat(3, red, blue)" repeats its list: a number, or the word
    // "auto" for all other gaps.
    public CssValue? ReadGapRepetition()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadPositiveInteger();
    }

    private CssValue? ReadGapRuleColors()
    {
        return ReadGapList(ReadAnyColor);
    }

    private CssValue? ReadGapRuleStyles()
    {
        return ReadGapList(ReadGapRuleStyle);
    }

    private CssValue? ReadGapRuleWidths()
    {
        return ReadGapList(ReadLineWidth);
    }

    private CssValue? ReadGapRuleStyle()
    {
        return ReadLonghand(CssPropertyId.BorderTopStyle);
    }

    // The distance between the end of the line and the lines that cross it
    private CssValue? ReadGapRuleInset()
    {
        return ReadKeyword(CssValueKeyword.OverlapJoin) ?? ReadAnyLengthOrPercentage();
    }

    // Chromium skips a comma at the end of the list.
    private CssListValue? ReadGapList(Func<CssValue?> readValue)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        var hasAutomaticRepeat = false;
        do
        {
            if (PeekFunction() is CssValueKeyword.Repeat)
            {
                if (ReadFunction(ReadArguments) is not { } repeat)
                {
                    return null;
                }

                var isAutomatic = repeat.Arguments[0] is CssKeywordValue;
                if (isAutomatic && hasAutomaticRepeat)
                {
                    return null;
                }

                hasAutomaticRepeat |= isAutomatic;
                values.Add(repeat);
            }
            else if (readValue() is { } value)
            {
                values.Add(value);
            }
            else
            {
                break;
            }
        }
        while (SkipComma());

        return values.Count == 0
            ? null
            : new CssListValue(CssListSeparator.Comma, values.DrainToImmutable());

        CssFunctionValue? ReadArguments()
        {
            return ReadGapRepetition() is { } count && SkipComma() && ReadCommaList(readValue) is { } list
                ? new CssFunctionValue(CssValueKeyword.Repeat, [count, list])
                : null;
        }
    }
}
