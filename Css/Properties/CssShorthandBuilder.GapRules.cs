// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The lines in the gaps between columns and rows
internal sealed partial class CssShorthandBuilder
{
    // The parts are the widths, the styles and the colors. The shorthand can only contain them if
    // the lists have the same structure.
    private CssListValue? BuildGapRules(ImmutableArray<CssValue> parts)
    {
        const int ColorIndex = 2;
        var widths = FindItems(parts[0]);
        var styles = FindItems(parts[1]);
        var colors = FindItems(parts[ColorIndex]);
        if (widths.Length != styles.Length || widths.Length != colors.Length)
        {
            return null;
        }

        var rules = ImmutableArray.CreateBuilder<CssValue>(widths.Length);
        for (var i = 0; i < widths.Length; i++)
        {
            if (BuildGapRule(widths[i], styles[i], colors[i]) is not { } rule)
            {
                return null;
            }

            rules.Add(rule);
        }

        return JoinWithCommas(rules.MoveToImmutable());
    }

    private CssValue? BuildGapRule(CssValue width, CssValue style, CssValue color)
    {
        var widthRepetition = width as CssFunctionValue;
        var styleRepetition = style as CssFunctionValue;
        var colorRepetition = color as CssFunctionValue;
        if (widthRepetition is null && styleRepetition is null && colorRepetition is null)
        {
            return BuildSingleGapRule(width, style, color);
        }

        // The first argument is the number of repetitions, and the second one is the list.
        if (widthRepetition?.Arguments is not [var count, var widths]
            || styleRepetition?.Arguments is not [var styleCount, var styles]
            || colorRepetition?.Arguments is not [var colorCount, var colors]
            || FindCommonValue([count, styleCount, colorCount]) is null
            || BuildGapRules([widths, styles, colors]) is not { } rules)
        {
            return null;
        }

        return new CssFunctionValue(CssValueKeyword.Repeat, [count, rules]);
    }

    private CssListValue BuildSingleGapRule(CssValue width, CssValue style, CssValue color)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        var hasStyle = !IsKeyword(style, CssValueKeyword.None);
        var hasColor = !_values.OmitsInitialValues || !IsKeyword(color, CssValueKeyword.Currentcolor);
        if (!_values.OmitsInitialValues || !IsKeyword(width, CssValueKeyword.Medium) || (!hasStyle && !hasColor))
        {
            values.Add(width);
        }

        if (hasStyle)
        {
            values.Add(style);
        }

        if (hasColor)
        {
            values.Add(color);
        }

        return JoinWithSpaces(values.DrainToImmutable());
    }

    // The parts are the start and the end at the outer edges, and then both at the crossings with
    // other gaps.
    private static CssValue BuildGapRuleInset(ImmutableArray<CssValue> parts)
    {
        const int EdgeCount = 2;
        return FindCommonValue(parts) ?? JoinWithSlashes([JoinWithSpaces(parts[..EdgeCount]), JoinWithSpaces(parts[EdgeCount..])]);
    }
}
