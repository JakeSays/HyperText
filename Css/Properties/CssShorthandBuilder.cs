// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Combines the values of several properties into the value of their shorthand, such as "margin".
// The text of the result is valid CSS.
internal sealed partial class CssShorthandBuilder
{
    private readonly CssShorthandSource _values;

    public CssShorthandBuilder(CssShorthandSource values)
    {
        _values = values;
    }

    // The result is null if the shorthand cannot express the values.
    public CssValue? Build(CssPropertyId shorthand)
    {
        switch (shorthand)
        {
            case CssPropertyId.BorderBlockEnd:
            case CssPropertyId.BorderBlockStart:
            case CssPropertyId.BorderBottom:
            case CssPropertyId.BorderInlineEnd:
            case CssPropertyId.BorderInlineStart:
            case CssPropertyId.BorderLeft:
            case CssPropertyId.BorderRight:
            case CssPropertyId.BorderTop:
            case CssPropertyId.FlexFlow:
            case CssPropertyId.ListStyle:
            case CssPropertyId.Outline:
            case CssPropertyId.TextEmphasis:
            case CssPropertyId.WebkitTextStroke:
                return BuildParts(shorthand);
            case CssPropertyId.Flex:
                return JoinWithSpaces(ReadParts(shorthand));
            case CssPropertyId.BorderBlockColor:
            case CssPropertyId.BorderBlockStyle:
            case CssPropertyId.BorderBlockWidth:
            case CssPropertyId.BorderInlineColor:
            case CssPropertyId.BorderInlineStyle:
            case CssPropertyId.BorderInlineWidth:
            case CssPropertyId.BorderSpacing:
            case CssPropertyId.ColumnRuleInsetCap:
            case CssPropertyId.ColumnRuleInsetJunction:
            case CssPropertyId.ContainIntrinsicSize:
            case CssPropertyId.CornerBlockEndShape:
            case CssPropertyId.CornerBlockStartShape:
            case CssPropertyId.CornerBottomShape:
            case CssPropertyId.CornerInlineEndShape:
            case CssPropertyId.CornerInlineStartShape:
            case CssPropertyId.CornerLeftShape:
            case CssPropertyId.CornerRightShape:
            case CssPropertyId.CornerTopShape:
            case CssPropertyId.Gap:
            case CssPropertyId.InsetBlock:
            case CssPropertyId.InsetInline:
            case CssPropertyId.InterestDelay:
            case CssPropertyId.MarginBlock:
            case CssPropertyId.MarginInline:
            case CssPropertyId.Overflow:
            case CssPropertyId.OverscrollBehavior:
            case CssPropertyId.PaddingBlock:
            case CssPropertyId.PaddingInline:
            case CssPropertyId.PlaceContent:
            case CssPropertyId.PlaceItems:
            case CssPropertyId.PlaceSelf:
            case CssPropertyId.RowRuleInsetCap:
            case CssPropertyId.RowRuleInsetJunction:
            case CssPropertyId.ScrollMarginBlock:
            case CssPropertyId.ScrollMarginInline:
            case CssPropertyId.ScrollPaddingBlock:
            case CssPropertyId.ScrollPaddingInline:
                return JoinPair(ReadParts(shorthand));
            case CssPropertyId.BorderColor:
            case CssPropertyId.BorderStyle:
            case CssPropertyId.BorderWidth:
            case CssPropertyId.CornerShape:
            case CssPropertyId.Inset:
            case CssPropertyId.Margin:
            case CssPropertyId.Padding:
            case CssPropertyId.ScrollMargin:
            case CssPropertyId.ScrollPadding:
                return new CssSidesValue(ReadParts(shorthand));
            case CssPropertyId.ColumnRuleInsetEnd:
            case CssPropertyId.ColumnRuleInsetStart:
            case CssPropertyId.Marker:
            case CssPropertyId.RowRuleInsetEnd:
            case CssPropertyId.RowRuleInsetStart:
            case CssPropertyId.RuleBreak:
            case CssPropertyId.RuleColor:
            case CssPropertyId.RuleInsetEnd:
            case CssPropertyId.RuleInsetStart:
            case CssPropertyId.RuleStyle:
            case CssPropertyId.RuleVisibilityItems:
            case CssPropertyId.RuleWidth:
                return FindCommonValue(ReadParts(shorthand));
            case CssPropertyId.Border when _values.OmitsInitialValues && !HaveInitialValues(CssProperties.GetLonghands(CssPropertyId.BorderImage)):
                // The shorthand would remove the image.
                return null;
            case CssPropertyId.Border:
                return BuildCommonValue(CssPropertyId.BorderTop, CssPropertyId.BorderRight, CssPropertyId.BorderBottom, CssPropertyId.BorderLeft);
            case CssPropertyId.BorderBlock:
                return BuildCommonValue(CssPropertyId.BorderBlockStart, CssPropertyId.BorderBlockEnd);
            case CssPropertyId.BorderInline:
                return BuildCommonValue(CssPropertyId.BorderInlineStart, CssPropertyId.BorderInlineEnd);
            case CssPropertyId.Rule:
                return BuildCommonValue(CssPropertyId.ColumnRule, CssPropertyId.RowRule);
            case CssPropertyId.RuleInset:
                return BuildCommonValue(CssPropertyId.ColumnRuleInset, CssPropertyId.RowRuleInset);
            case CssPropertyId.RuleInsetCap:
                return BuildCommonValue(CssPropertyId.ColumnRuleInsetCap, CssPropertyId.RowRuleInsetCap);
            case CssPropertyId.RuleInsetJunction:
                return BuildCommonValue(CssPropertyId.ColumnRuleInsetJunction, CssPropertyId.RowRuleInsetJunction);
            case CssPropertyId.ColumnRule:
            case CssPropertyId.RowRule:
                return BuildGapRules(ReadParts(shorthand));
            case CssPropertyId.ColumnRuleInset:
            case CssPropertyId.RowRuleInset:
                return BuildGapRuleInset(ReadParts(shorthand));
            case CssPropertyId.BorderImage:
            case CssPropertyId.WebkitMaskBoxImage:
                return BuildBorderImage(shorthand);
            case CssPropertyId.BorderRadius:
                return BuildRadius(ReadParts(shorthand));
            case CssPropertyId.Background:
                return BuildBackground();
            case CssPropertyId.Mask:
                return BuildMask();
            case CssPropertyId.BackgroundPosition:
            case CssPropertyId.MaskPosition:
                return BuildPositions(ReadParts(shorthand));
            case CssPropertyId.Animation:
                return BuildAnimations();
            case CssPropertyId.Transition:
                return BuildTransitions();
            case CssPropertyId.AnimationRange:
            case CssPropertyId.TimelineTriggerActivationRange:
                return BuildRanges(ReadParts(shorthand), CssValueKeyword.Normal);
            case CssPropertyId.TimelineTriggerActiveRange:
                return BuildRanges(ReadParts(shorthand), CssValueKeyword.Auto);
            case CssPropertyId.ScrollTimeline:
            case CssPropertyId.ViewTimeline:
                return BuildTimelines(ReadParts(shorthand));
            case CssPropertyId.TimelineTrigger:
                return BuildTimelineTriggers();
            case CssPropertyId.Font:
                return BuildFont();
            case CssPropertyId.FontSynthesis:
                return BuildFontSynthesis();
            case CssPropertyId.FontVariant:
                return BuildFontVariant(ReadParts(shorthand));
            case CssPropertyId.Grid:
                return BuildGrid();
            case CssPropertyId.GridArea:
                return BuildGridArea(ReadParts(shorthand));
            case CssPropertyId.GridColumn:
            case CssPropertyId.GridRow:
                return BuildGridLines(ReadParts(shorthand));
            case CssPropertyId.GridTemplate:
                return BuildGridTemplate(ReadParts(shorthand));
            case CssPropertyId.Columns:
                return BuildColumns();
            case CssPropertyId.Container:
                return BuildContainer();
            case CssPropertyId.Offset:
                return BuildOffset();
            case CssPropertyId.PageBreakAfter:
            case CssPropertyId.PageBreakBefore:
                return ConvertPageBreak(ReadParts(shorthand)[0]);
            case CssPropertyId.PageBreakInside:
                return ConvertBreakInside(ReadParts(shorthand)[0], CssValueKeyword.AvoidPage);
            case CssPropertyId.WebkitColumnBreakAfter:
            case CssPropertyId.WebkitColumnBreakBefore:
                return ConvertColumnBreak(ReadParts(shorthand)[0]);
            case CssPropertyId.WebkitColumnBreakInside:
                return ConvertBreakInside(ReadParts(shorthand)[0], CssValueKeyword.AvoidColumn);
            case CssPropertyId.PositionTry:
                return BuildPositionTry();
            case CssPropertyId.TextBox:
                return BuildTextBox();
            case CssPropertyId.TextDecoration:
                return BuildTextDecoration();
            case CssPropertyId.TextWrap:
                return BuildTextWrap();
            case CssPropertyId.WhiteSpace:
                return BuildWhiteSpace();
            default:
                throw new ArgumentOutOfRangeException(nameof(shorthand), shorthand, "The property is not a shorthand.");
        }
    }

    private CssValue Read(CssPropertyId property)
    {
        return _values.GetValue(property);
    }

    // The parts of a shorthand whose text can have them in any order and leave some of them out
    private CssListValue BuildParts(CssPropertyId shorthand)
    {
        var parts = ReadParts(shorthand);
        if (!_values.OmitsInitialValues)
        {
            return JoinWithSpaces(parts);
        }

        var properties = CssProperties.GetLonghands(shorthand);
        var values = ImmutableArray.CreateBuilder<CssValue>(parts.Length);
        for (var i = 0; i < parts.Length; i++)
        {
            if (!CssValue.AreEqual(parts[i], _values.GetInitialValue(properties[i])))
            {
                values.Add(parts[i]);
            }
        }

        if (values.Count == 0)
        {
            // The style of a line and the marker of a list are the parts that most authors use.
            var usualPart = shorthand is CssPropertyId.ListStyle
                ? parts[^1]
                : parts.FirstOrDefault(static part => IsKeyword(part, CssValueKeyword.None), parts[0]);
            values.Add(usualPart);
        }

        return JoinWithSpaces(values.DrainToImmutable());
    }

    private ImmutableArray<CssValue> ReadParts(CssPropertyId shorthand)
    {
        var properties = CssProperties.GetLonghands(shorthand);
        var values = ImmutableArray.CreateBuilder<CssValue>(properties.Length);
        foreach (var property in properties)
        {
            values.Add(Read(property));
        }

        return values.MoveToImmutable();
    }

    // The values of a property that is a list, for example with one value for each layer of the
    // background
    private ImmutableArray<CssValue> ReadItems(CssPropertyId property)
    {
        return FindItems(Read(property));
    }

    private static ImmutableArray<CssValue> FindItems(CssValue value)
    {
        return value is CssListValue { Separator: CssListSeparator.Comma } list
            ? list.Values
            : [value];
    }

    // A shorter list repeats until the longest one ends.
    private static CssValue GetRepeated(ImmutableArray<CssValue> items, int index)
    {
        return items[index % items.Length];
    }

    private static bool IsKeyword(CssValue value, CssValueKeyword keyword)
    {
        return value is CssKeywordValue keywordValue && keywordValue.Keyword == keyword;
    }

    private static CssListValue JoinWithSpaces(ImmutableArray<CssValue> values)
    {
        return new CssListValue(CssListSeparator.Space, values);
    }

    private static CssListValue JoinWithCommas(ImmutableArray<CssValue> values)
    {
        return new CssListValue(CssListSeparator.Comma, values);
    }

    private static CssListValue JoinWithSlashes(ImmutableArray<CssValue> values)
    {
        return new CssListValue(CssListSeparator.Slash, values);
    }

    // A single value stands for both.
    private static CssValue JoinPair(ImmutableArray<CssValue> values)
    {
        return CssValue.AreEqual(values[0], values[1])
            ? values[0]
            : JoinWithSpaces(values);
    }

    // The value that all parts have. It is null if they differ.
    private static CssValue? FindCommonValue(ImmutableArray<CssValue> values)
    {
        foreach (var value in values)
        {
            if (!CssValue.AreEqual(value, values[0]))
            {
                return null;
            }
        }

        return values[0];
    }

    // The same for parts that are shorthands themselves
    private CssValue? BuildCommonValue(params ReadOnlySpan<CssPropertyId> shorthands)
    {
        var result = Build(shorthands[0]);
        foreach (var shorthand in shorthands[1..])
        {
            if (result is null || Build(shorthand) is not { } value || !CssValue.AreEqual(result, value))
            {
                return null;
            }
        }

        return result;
    }
}
