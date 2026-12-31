// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The size of boxes, the space around them and their borders. In quirks mode, the unit is optional
// for the old properties of the four sides, but not for those of the start and the end of a line or
// a block.
internal sealed partial class CssValueReader
{
    private const CssMathOptions SizeOptions = CssMathOptions.AnchorSize | CssMathOptions.ContentSize;

    // In a shorthand, a number that lacks a unit would have several meanings.
    private bool HasUnitlessQuirk => _shorthand is null;

    private CssValue? ReadBoxSize()
    {
        return ReadBoxSize(true);
    }

    private CssValue? ReadLogicalBoxSize()
    {
        return ReadBoxSize(false);
    }

    private CssValue? ReadMaximumBoxSize()
    {
        return ReadMaximumBoxSize(true);
    }

    private CssValue? ReadLogicalMaximumBoxSize()
    {
        return ReadMaximumBoxSize(false);
    }

    private CssValue? ReadBoxSize(bool hasUnitlessQuirk)
    {
        if (PeekKeyword() is { } keyword)
        {
            return keyword is CssValueKeyword.Auto || IsContentSize(keyword)
                ? ReadKeyword(keyword)
                : null;
        }

        return ReadLengthOrPercentage(CssNumberRange.NonNegative, hasUnitlessQuirk, SizeOptions | CssMathOptions.AutoSize);
    }

    private CssValue? ReadMaximumBoxSize(bool hasUnitlessQuirk)
    {
        if (PeekKeyword() is { } keyword)
        {
            return keyword is CssValueKeyword.None || IsContentSize(keyword)
                ? ReadKeyword(keyword)
                : null;
        }

        return ReadLengthOrPercentage(CssNumberRange.NonNegative, hasUnitlessQuirk, SizeOptions);
    }

    private CssValue? ReadFlexBasis()
    {
        const CssMathOptions Options = CssMathOptions.ContentSize | CssMathOptions.AutoSize | CssMathOptions.FlexBasisSize;
        return ReadFlexBasisKeyword() ?? ReadLengthOrPercentage(CssNumberRange.NonNegative, false, Options);
    }

    public CssValue? ReadFlexBasisKeyword()
    {
        return ReadKeyword(
            CssValueKeyword.Auto,
            CssValueKeyword.Content,
            CssValueKeyword.MinContent,
            CssValueKeyword.MaxContent,
            CssValueKeyword.FitContent,
            CssValueKeyword.Stretch);
    }

    private CssValue? ReadMargin()
    {
        return ReadAutoOrLength(true, CssMathOptions.AnchorSize);
    }

    private CssValue? ReadLogicalMargin()
    {
        return ReadAutoOrLength(false, CssMathOptions.AnchorSize);
    }

    // The distance from the edge of the containing block.
    private CssValue? ReadOffset()
    {
        return ReadAutoOrLength(HasUnitlessQuirk, CssMathOptions.Anchor | CssMathOptions.AnchorSize);
    }

    private CssValue? ReadLogicalOffset()
    {
        return ReadAutoOrLength(false, CssMathOptions.Anchor | CssMathOptions.AnchorSize);
    }

    private CssValue? ReadAutoOrLength(bool hasUnitlessQuirk, CssMathOptions options)
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadLengthOrPercentage(CssNumberRange.All, hasUnitlessQuirk, options);
    }

    private CssValue? ReadPadding()
    {
        return ReadLengthOrPercentage(CssNumberRange.NonNegative, true);
    }

    private CssValue? ReadLogicalPadding()
    {
        return ReadLengthOrPercentage(CssNumberRange.NonNegative);
    }

    private CssValue? ReadScrollPadding()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadLengthOrPercentage(CssNumberRange.NonNegative);
    }

    private CssValue? ReadAnyLength()
    {
        return ReadLength(CssNumberRange.All);
    }

    private CssValue? ReadNonNegativeLength()
    {
        return ReadLength(CssNumberRange.NonNegative);
    }

    private CssValue? ReadGapLength()
    {
        return ReadKeyword(CssValueKeyword.Normal) ?? ReadLengthOrPercentage(CssNumberRange.NonNegative);
    }

    private CssValue? ReadBorderWidthSide()
    {
        return ReadLineWidth(_shorthand is null or CssPropertyId.BorderWidth);
    }

    private CssValue? ReadLineWidth()
    {
        return ReadLineWidth(false);
    }

    private CssValue? ReadLineWidth(bool hasUnitlessQuirk)
    {
        return ReadKeyword(CssValueKeyword.Thin, CssValueKeyword.Medium, CssValueKeyword.Thick)
            ?? ReadLength(CssNumberRange.NonNegative, hasUnitlessQuirk);
    }

    private CssValue? ReadBorderColorSide()
    {
        return _shorthand is null or CssPropertyId.BorderColor
            ? ReadColorOrQuirk()
            : ReadColor();
    }

    private CssValue? ReadOutlineColor()
    {
        return ReadKeyword(CssValueKeyword.WebkitFocusRingColor) ?? ReadColor();
    }

    private CssValue? ReadBoxShadow()
    {
        return ReadShadow(true);
    }

    private CssPairValue? ReadBorderRadiusCorner()
    {
        if (ReadLengthOrPercentage(CssNumberRange.NonNegative) is not { } horizontal)
        {
            return null;
        }

        var vertical = ReadLengthOrPercentage(CssNumberRange.NonNegative) ?? horizontal;
        return new CssPairValue(horizontal, vertical);
    }

    // The words after "display". Two or three of them describe the outside and the inside of the
    // box separately.
    private CssValue? ReadDisplay()
    {
        if (PeekKeyword() is not { } first)
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        if (PeekKeyword() is not { } second)
        {
            var single = first is CssValueKeyword.Flow
                ? CssValueKeyword.Block
                : first;
            return IsDisplay(single)
                ? CssKeywordValue.Create(single)
                : null;
        }

        _stream.ReadAndSkipWhiteSpace();
        var third = PeekKeyword();
        if (third is not null)
        {
            _stream.ReadAndSkipWhiteSpace();
        }

        return CombineDisplay(first, second, third);
    }

    private static bool IsDisplay(CssValueKeyword keyword)
    {
        return IsDisplayOutside(keyword) || IsDisplayInside(keyword) || keyword is
            CssValueKeyword.None or
            CssValueKeyword.Contents or
            CssValueKeyword.ListItem or
            CssValueKeyword.InlineBlock or
            CssValueKeyword.InlineTable or
            CssValueKeyword.InlineFlex or
            CssValueKeyword.InlineGrid or
            CssValueKeyword.WebkitBox or
            CssValueKeyword.WebkitInlineBox or
            CssValueKeyword.WebkitFlex or
            CssValueKeyword.WebkitInlineFlex or
            CssValueKeyword.TableRowGroup or
            CssValueKeyword.TableHeaderGroup or
            CssValueKeyword.TableFooterGroup or
            CssValueKeyword.TableRow or
            CssValueKeyword.TableColumnGroup or
            CssValueKeyword.TableColumn or
            CssValueKeyword.TableCell or
            CssValueKeyword.TableCaption or
            CssValueKeyword.RubyText;
    }

    private static bool IsDisplayOutside(CssValueKeyword keyword)
    {
        return keyword is CssValueKeyword.Inline or CssValueKeyword.Block;
    }

    private static bool IsDisplayInside(CssValueKeyword keyword)
    {
        return keyword is
            CssValueKeyword.FlowRoot or
            CssValueKeyword.Flow or
            CssValueKeyword.Table or
            CssValueKeyword.Flex or
            CssValueKeyword.Grid or
            CssValueKeyword.Math or
            CssValueKeyword.Ruby;
    }

    // Each word has to be of another kind. The result is as short as possible: "inline flow-root"
    // is "inline-block".
    private static CssValue? CombineDisplay(params ReadOnlySpan<CssValueKeyword?> keywords)
    {
        CssValueKeyword? outside = null;
        CssValueKeyword? inside = null;
        var isListItem = false;
        foreach (var item in keywords)
        {
            if (item is not { } keyword)
            {
                continue;
            }

            if (outside is null && IsDisplayOutside(keyword))
            {
                outside = keyword;
            }
            else if (inside is null && IsDisplayInside(keyword))
            {
                inside = keyword;
            }
            else if (!isListItem && keyword is CssValueKeyword.ListItem)
            {
                isListItem = true;
            }
            else
            {
                return null;
            }
        }

        if (isListItem && inside is not (null or CssValueKeyword.Flow or CssValueKeyword.FlowRoot))
        {
            return null;
        }

        var isBlock = outside is CssValueKeyword.Block;
        var isInline = outside is CssValueKeyword.Inline;
        switch (inside)
        {
            case CssValueKeyword.Flow:
                if (outside is not null || isListItem)
                {
                    inside = null;
                }

                break;
            case CssValueKeyword.Math:
            case CssValueKeyword.Ruby:
                if (isInline)
                {
                    outside = null;
                }

                break;
            case { } keyword when isInline && !isListItem:
                outside = null;
                inside = GetInlineDisplay(keyword);
                break;
            case not null when isBlock:
                outside = null;
                break;
            default:
                // All others need both words.
                break;
        }

        if (isListItem && isBlock)
        {
            outside = null;
        }

        var values = ImmutableArray.CreateBuilder<CssValue>();
        AddKeyword(values, outside);
        AddKeyword(values, inside);
        if (isListItem)
        {
            AddKeyword(values, CssValueKeyword.ListItem);
        }

        return values.Count == 1
            ? values[0]
            : new CssListValue(CssListSeparator.Space, values.DrainToImmutable());
    }

    private static CssValueKeyword GetInlineDisplay(CssValueKeyword inside)
    {
        return inside switch
        {
            CssValueKeyword.Flex => CssValueKeyword.InlineFlex,
            CssValueKeyword.FlowRoot => CssValueKeyword.InlineBlock,
            CssValueKeyword.Grid => CssValueKeyword.InlineGrid,
            CssValueKeyword.Table => CssValueKeyword.InlineTable,
            _ => throw new ArgumentOutOfRangeException(nameof(inside), inside, "The value does not have an inline form."),
        };
    }

    private static void AddKeyword(ImmutableArray<CssValue>.Builder values, CssValueKeyword? keyword)
    {
        if (keyword is not null)
        {
            values.Add(CssKeywordValue.Create(keyword.Value));
        }
    }

    private CssValue? ReadNonNegativeNumber()
    {
        return ReadNumber(CssNumberRange.NonNegative);
    }

    private CssValue? ReadAnyNumber()
    {
        return ReadNumber(CssNumberRange.All);
    }

    private CssValue? ReadAnyInteger()
    {
        return ReadInteger();
    }

    private CssValue? ReadPositiveInteger()
    {
        return ReadInteger(CssNumberRange.PositiveInteger);
    }

    private CssValue? ReadZIndex()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadInteger(allowsPercentage: false);
    }

    private CssValue? ReadAlphaValue()
    {
        return ReadNumberOrPercentage(CssNumberRange.All);
    }

    private CssValue? ReadAnyColor()
    {
        return ReadColor();
    }

    private CssValue? ReadAutoOrColor()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadColor();
    }

    private CssValue? ReadZoom()
    {
        return ReadKeyword(CssValueKeyword.Normal)
            ?? ReadPercentage(CssNumberRange.NonNegative)
            ?? ReadNumber(CssNumberRange.NonNegative);
    }

    private CssValue? ReadFlexWrap()
    {
        if (ReadKeyword(CssValueKeyword.Nowrap) is { } none)
        {
            return none;
        }

        // The usual direction does not appear next to the other word.
        var wrap = ReadKeyword(CssValueKeyword.Wrap, CssValueKeyword.WrapReverse);
        var balance = ReadKeyword(CssValueKeyword.Balance);
        wrap ??= ReadKeyword(CssValueKeyword.Wrap, CssValueKeyword.WrapReverse);
        if (balance is null || wrap is null)
        {
            return balance ?? wrap;
        }

        return wrap.Keyword is CssValueKeyword.Wrap
            ? balance
            : new CssListValue(CssListSeparator.Space, [wrap, balance]);
    }

    private CssValue? ReadAspectRatio()
    {
        var automatic = ReadKeyword(CssValueKeyword.Auto);
        if (ReadRatio() is not { } ratio)
        {
            return automatic;
        }

        automatic ??= ReadKeyword(CssValueKeyword.Auto);
        return automatic is null
            ? ratio
            : new CssListValue(CssListSeparator.Space, [automatic, ratio]);
    }

    private CssRatioValue? ReadRatio()
    {
        var start = _stream.Position;
        if (ReadNumber(CssNumberRange.NonNegative) is not { } width)
        {
            return null;
        }

        if (!SkipSlash())
        {
            return new CssRatioValue(width, CssNumericValue.Create(1, CssUnit.Integer));
        }

        if (ReadNumber(CssNumberRange.NonNegative) is { } height)
        {
            return new CssRatioValue(width, height);
        }

        _stream.Restore(start);
        return null;
    }

    // Reads "rect(1px, 2px, 3px, 4px)", where all commas can be missing.
    private CssValue? ReadClip()
    {
        const int SideCount = 4;
        if (ReadKeyword(CssValueKeyword.Auto) is { } keyword)
        {
            return keyword;
        }

        return PeekFunction() is CssValueKeyword.Rect
            ? ReadFunction(ReadArguments)
            : null;

        CssFunctionValue? ReadArguments()
        {
            var sides = ImmutableArray.CreateBuilder<CssValue>(SideCount);
            var hasCommas = false;
            while (sides.Count < SideCount)
            {
                if (sides.Count == 1)
                {
                    hasCommas = SkipComma();
                }
                else if (sides.Count > 1 && hasCommas && !SkipComma())
                {
                    return null;
                }

                if ((ReadKeyword(CssValueKeyword.Auto) ?? ReadLength(CssNumberRange.All, true)) is not { } side)
                {
                    return null;
                }

                sides.Add(side);
            }

            return new CssFunctionValue(CssValueKeyword.Rect, sides.DrainToImmutable());
        }
    }

    private CssValue? ReadColumnLength()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadLength(CssNumberRange.NonNegative);
    }

    private CssValue? ReadColumnCount()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadPositiveInteger();
    }

    // The size of a box whose content is not loaded yet. With "auto", the last known size has
    // priority.
    private CssValue? ReadIntrinsicSize()
    {
        var automatic = ReadKeyword(CssValueKeyword.Auto);
        var size = ReadLength(CssNumberRange.NonNegative) ?? ReadKeyword(CssValueKeyword.None);
        return size is null || automatic is null
            ? size
            : new CssListValue(CssListSeparator.Space, [automatic, size]);
    }

    private CssValue? ReadObjectPosition()
    {
        return ReadPosition();
    }

    // The third value is the depth.
    private CssListValue? ReadTransformOrigin()
    {
        if (!ReadSimplePosition(out var x, out var y) || x is null || y is null)
        {
            return null;
        }

        return ReadLength(CssNumberRange.All) is { } depth
            ? new CssListValue(CssListSeparator.Space, [x, y, depth])
            : new CssListValue(CssListSeparator.Space, [x, y]);
    }
}
