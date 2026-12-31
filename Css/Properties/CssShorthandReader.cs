// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Reads a value that stands for several properties, and creates a declaration for each of them.
// Text can be left over after the value, and then the caller treats the whole declaration as an
// error.
internal sealed partial class CssShorthandReader
{
    // The values for the properties that the source does not mention.
    private static readonly CssKeywordValue Initial = CssKeywordValue.Create(CssValueKeyword.Initial);
    private static readonly CssKeywordValue Normal = CssKeywordValue.Create(CssValueKeyword.Normal);
    private static readonly CssKeywordValue Automatic = CssKeywordValue.Create(CssValueKeyword.Auto);
    private static readonly CssKeywordValue None = CssKeywordValue.Create(CssValueKeyword.None);

    private readonly CssTokenStream _stream;
    private readonly CssValueReader _values;

    private CssPropertyId _shorthand;
    private bool _isAlias;
    private List<CssDeclaration> _output = [];

    public CssShorthandReader(CssTokenStream stream, CssValueReader values)
    {
        _stream = stream;
        _values = values;
    }

    // If the result is false, the output can contain some of the properties.
    public bool Read(CssPropertyId shorthand, bool isAlias, List<CssDeclaration> output)
    {
        _shorthand = shorthand;
        _isAlias = isAlias;
        _output = output;
        return ReadProperty(shorthand);
    }

    private void Add(CssPropertyId property, CssValue value, bool isImplicit = false)
    {
        _output.Add(new CssDeclaration(property, value, false, _shorthand, isImplicit));
    }

    // Adds the same value for all properties of another shorthand.
    private void AddAll(CssPropertyId shorthand, CssValue value)
    {
        foreach (var property in CssProperties.GetLonghands(shorthand))
        {
            Add(property, value);
        }
    }

    // Two values for two properties. A single one applies to both.
    private bool ReadPair()
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        if (_values.ReadLonghand(properties[0]) is not { } first)
        {
            return false;
        }

        var second = _values.ReadLonghand(properties[1]) ?? first;
        Add(properties[0], first);
        Add(properties[1], second);
        return true;
    }

    // Up to four values for the top, the right, the bottom and the left side. A missing side is the
    // same as the opposite one.
    private bool ReadSides()
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        if (_values.ReadLonghand(properties[0]) is not { } top)
        {
            return false;
        }

        var right = _values.ReadLonghand(properties[1]);
        var bottom = right is null
            ? null
            : _values.ReadLonghand(properties[2]);
        var left = bottom is null
            ? null
            : _values.ReadLonghand(properties[3]);
        right ??= top;
        Add(properties[0], top);
        Add(properties[1], right);
        Add(properties[2], bottom ?? top);
        Add(properties[3], left ?? right);
        return true;
    }

    // The values can be in any order, because each of them only fits one property. All others get
    // the word "initial".
    private bool ReadAnyOrder()
    {
        return ReadAnyOrder(_ => Initial);
    }

    private bool ReadAnyOrderWithInitialValues()
    {
        return ReadAnyOrder(CssInitialValues.GetValue);
    }

    private bool ReadAnyOrder(Func<CssPropertyId, CssValue> selectDefault)
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        var values = new CssValue?[properties.Length];
        var hasValue = false;
        while (ReadNext())
        {
            hasValue = true;
        }

        if (!hasValue)
        {
            return false;
        }

        for (var i = 0; i < values.Length; i++)
        {
            Add(properties[i], values[i] ?? selectDefault(properties[i]));
        }

        return true;

        bool ReadNext()
        {
            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] is null)
                {
                    values[i] = _values.ReadLonghand(properties[i]);
                    if (values[i] is not null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    // The width, the style and the color of a border in any order. Chromium skips commas between
    // them.
    private bool ReadBorderParts(out CssValue width, out CssValue style, out CssValue color)
    {
        CssValue? foundWidth = null;
        CssValue? foundStyle = null;
        CssValue? foundColor = null;
        while (ReadNext())
        {
            _values.SkipComma();
        }

        width = foundWidth ?? CssKeywordValue.Create(CssValueKeyword.Medium);
        style = foundStyle ?? None;
        color = foundColor ?? CssKeywordValue.Create(CssValueKeyword.Currentcolor);
        return foundWidth is not null || foundStyle is not null || foundColor is not null;

        bool ReadNext()
        {
            if (foundWidth is null)
            {
                foundWidth = _values.ReadLonghand(CssPropertyId.BorderTopWidth);
                if (foundWidth is not null)
                {
                    return true;
                }
            }

            if (foundStyle is null)
            {
                foundStyle = _values.ReadLonghand(CssPropertyId.BorderTopStyle);
                if (foundStyle is not null)
                {
                    return true;
                }
            }

            if (foundColor is not null)
            {
                return false;
            }

            foundColor = _values.ReadLonghand(CssPropertyId.BorderTopColor);
            return foundColor is not null;
        }
    }

    private bool ReadBorder()
    {
        if (!ReadBorderParts(out var width, out var style, out var color))
        {
            return false;
        }

        AddAll(CssPropertyId.BorderWidth, width);
        AddAll(CssPropertyId.BorderStyle, style);
        AddAll(CssPropertyId.BorderColor, color);

        // An image instead of the lines would hide them.
        foreach (var property in CssProperties.GetLonghands(CssPropertyId.BorderImage))
        {
            Add(property, CssInitialValues.GetValue(property), true);
        }

        return true;
    }

    private bool ReadBorderBlock()
    {
        return ReadLogicalBorder(CssPropertyId.BorderBlockWidth, CssPropertyId.BorderBlockStyle, CssPropertyId.BorderBlockColor);
    }

    private bool ReadBorderInline()
    {
        return ReadLogicalBorder(CssPropertyId.BorderInlineWidth, CssPropertyId.BorderInlineStyle, CssPropertyId.BorderInlineColor);
    }

    private bool ReadLogicalBorder(CssPropertyId widths, CssPropertyId styles, CssPropertyId colors)
    {
        if (!ReadBorderParts(out var width, out var style, out var color))
        {
            return false;
        }

        AddAll(widths, width);
        AddAll(styles, style);
        AddAll(colors, color);
        return true;
    }

    // The horizontal radius of all corners, and after "/" the vertical one.
    private bool ReadBorderRadius()
    {
        const int CornerCount = 4;
        var horizontal = ReadRadii();
        if (horizontal.Count == 0)
        {
            return false;
        }

        var vertical = horizontal;
        if (_values.SkipSlash())
        {
            vertical = ReadRadii();
            if (vertical.Count == 0)
            {
                return false;
            }
        }
        else if (_isAlias && horizontal.Count == 2)
        {
            // In the old property, the second value is the vertical radius.
            vertical = [horizontal[1]];
            horizontal = [horizontal[0]];
        }

        ReadOnlySpan<CssPropertyId> corners =
        [
            CssPropertyId.BorderTopLeftRadius,
            CssPropertyId.BorderTopRightRadius,
            CssPropertyId.BorderBottomRightRadius,
            CssPropertyId.BorderBottomLeftRadius,
        ];
        for (var i = 0; i < corners.Length; i++)
        {
            Add(corners[i], new CssPairValue(GetCorner(horizontal, i), GetCorner(vertical, i)));
        }

        return true;

        List<CssValue> ReadRadii()
        {
            var radii = new List<CssValue>(CornerCount);
            while (radii.Count < CornerCount && _values.ReadLengthOrPercentage(CssNumberRange.NonNegative) is { } radius)
            {
                radii.Add(radius);
            }

            return radii;
        }

        // A missing corner is the same as the opposite one.
        static CssValue GetCorner(List<CssValue> radii, int index)
        {
            var source = index;
            while (source >= radii.Count)
            {
                source = source == 1
                    ? 0
                    : source - 2;
            }

            return radii[source];
        }
    }

    private bool ReadBorderSpacing()
    {
        if (_values.ReadLength(CssNumberRange.NonNegative, true) is not { } horizontal)
        {
            return false;
        }

        var vertical = _values.ReadLength(CssNumberRange.NonNegative, true) ?? horizontal;
        Add(CssPropertyId.WebkitBorderHorizontalSpacing, horizontal);
        Add(CssPropertyId.WebkitBorderVerticalSpacing, vertical);
        return true;
    }

    // Reads "1 1 100px". A size can be in front of the numbers or after them.
    private bool ReadFlex()
    {
        if (_values.SkipKeyword(CssValueKeyword.None))
        {
            var zero = CssNumericValue.Create(0, CssUnit.Integer);
            AddFlex(zero, zero, Automatic);
            return true;
        }

        CssValue? grow = null;
        CssValue? shrink = null;
        CssValue? basis = null;
        bool hasNew;
        do
        {
            hasNew = ReadNext();
        }
        while (hasNew);

        if (grow is null && basis is null)
        {
            return false;
        }

        var one = CssNumericValue.Create(1, CssUnit.Integer);
        AddFlex(grow ?? one, shrink ?? one, basis ?? CssNumericValue.Create(0, CssUnit.Percentage));
        return true;

        bool ReadNext()
        {
            var start = _stream.Position;
            if (_values.ReadNumber(CssNumberRange.NonNegative) is { } number)
            {
                if (grow is null)
                {
                    grow = number;
                }
                else if (shrink is null)
                {
                    shrink = number;
                }
                else if (basis is null && number is CssNumericValue { Number: 0 })
                {
                    basis = CssNumericValue.Create(0, CssUnit.Pixel);
                }
                else
                {
                    _stream.Restore(start);
                    return false;
                }

                return true;
            }

            if (basis is not null)
            {
                return false;
            }

            basis = _values.ReadFlexBasisKeyword() ?? _values.ReadLengthOrPercentage(CssNumberRange.NonNegative);
            if (basis is not null && grow is not null)
            {
                // The size must not be between the two numbers.
                shrink ??= CssNumericValue.Create(1, CssUnit.Integer);
            }

            return basis is not null;
        }
    }

    private void AddFlex(CssValue grow, CssValue shrink, CssValue basis)
    {
        Add(CssPropertyId.FlexGrow, grow);
        Add(CssPropertyId.FlexShrink, shrink);
        Add(CssPropertyId.FlexBasis, basis);
    }

    // The word "none" applies to the type or to the image, depending on which one has another
    // value.
    private bool ReadListStyle()
    {
        CssKeywordValue? none = null;
        CssValue? position = null;
        CssValue? image = null;
        CssValue? type = null;
        bool hasNew;
        do
        {
            hasNew = ReadNext();
        }
        while (hasNew);

        if (none is not null)
        {
            if (type is null)
            {
                type = none;
            }
            else if (image is null)
            {
                image = none;
            }
            else
            {
                return false;
            }
        }

        if (position is null && image is null && type is null)
        {
            return false;
        }

        Add(CssPropertyId.ListStylePosition, position ?? Initial);
        Add(CssPropertyId.ListStyleImage, image ?? Initial);
        Add(CssPropertyId.ListStyleType, type ?? Initial);
        return true;

        bool ReadNext()
        {
            if (none is null)
            {
                none = _values.ReadKeyword(CssValueKeyword.None);
                if (none is not null)
                {
                    return true;
                }
            }

            if (position is null)
            {
                position = _values.ReadLonghand(CssPropertyId.ListStylePosition);
                if (position is not null)
                {
                    return true;
                }
            }

            if (image is null)
            {
                image = _values.ReadLonghand(CssPropertyId.ListStyleImage);
                if (image is not null)
                {
                    return true;
                }
            }

            if (type is not null)
            {
                return false;
            }

            type = _values.ReadLonghand(CssPropertyId.ListStyleType);
            return type is not null;
        }
    }

    // Two words for the alignment in both directions. A single one applies to both if possible.
    private bool ReadPlaceContent()
    {
        var start = _stream.Position;
        var isBaseline = _values.IsAtBaseline();
        if (_values.ReadLonghand(CssPropertyId.AlignContent) is not { } align)
        {
            return false;
        }

        var justify = _values.ReadLonghand(CssPropertyId.JustifyContent);
        if (justify is null && isBaseline)
        {
            justify = CssKeywordValue.Create(CssValueKeyword.Start);
        }
        else if (justify is null)
        {
            _stream.Restore(start);
            justify = _values.ReadLonghand(CssPropertyId.JustifyContent);
            if (justify is null)
            {
                return false;
            }
        }

        Add(CssPropertyId.AlignContent, align);
        Add(CssPropertyId.JustifyContent, justify);
        return true;
    }

    private bool ReadPlaceItems()
    {
        return ReadPlace(CssPropertyId.AlignItems, CssPropertyId.JustifyItems);
    }

    private bool ReadPlaceSelf()
    {
        return ReadPlace(CssPropertyId.AlignSelf, CssPropertyId.JustifySelf);
    }

    private bool ReadPlace(CssPropertyId alignProperty, CssPropertyId justifyProperty)
    {
        var start = _stream.Position;
        if (_values.ReadLonghand(alignProperty) is not { } align)
        {
            return false;
        }

        var end = _stream.Position;
        var justify = _values.ReadLonghand(justifyProperty);
        if (justify is null)
        {
            _stream.Restore(start);
            justify = _values.ReadLonghand(justifyProperty);
            if (justify is null || _stream.Position != end)
            {
                return false;
            }
        }

        Add(alignProperty, align);
        Add(justifyProperty, justify);
        return true;
    }

    // The old words stand for two properties. "pre" keeps all white space and line breaks, for
    // example.
    private bool ReadWhiteSpace()
    {
        var start = _stream.Position;
        var keyword = _values.ReadKeyword(
            CssValueKeyword.Normal,
            CssValueKeyword.Nowrap,
            CssValueKeyword.Pre,
            CssValueKeyword.PreLine,
            CssValueKeyword.PreWrap,
            CssValueKeyword.BreakSpaces);
        if (keyword is null || !(_stream.IsAtEnd || _stream.Peek().IsDelimiter('!')))
        {
            // The word can also belong to one of the two properties.
            _stream.Restore(start);
            return ReadAnyOrder();
        }

        var collapse = keyword.Keyword switch
        {
            CssValueKeyword.Normal or CssValueKeyword.Nowrap => CssValueKeyword.Collapse,
            CssValueKeyword.Pre or CssValueKeyword.PreWrap => CssValueKeyword.Preserve,
            CssValueKeyword.PreLine => CssValueKeyword.PreserveBreaks,
            CssValueKeyword.BreakSpaces => CssValueKeyword.BreakSpaces,
            _ => throw new InvalidOperationException("The keyword is not defined."),
        };
        var wrapMode = keyword.Keyword is CssValueKeyword.Nowrap or CssValueKeyword.Pre
            ? CssValueKeyword.Nowrap
            : CssValueKeyword.Wrap;
        Add(CssPropertyId.WhiteSpaceCollapse, CssKeywordValue.Create(collapse));
        Add(CssPropertyId.TextWrapMode, CssKeywordValue.Create(wrapMode));
        return true;
    }

    private bool ReadPageBreakBetween()
    {
        return ReadBreak(
            CssValueKeyword.Page,
            CssValueKeyword.Auto,
            CssValueKeyword.Avoid,
            CssValueKeyword.Left,
            CssValueKeyword.Right);
    }

    private bool ReadColumnBreakBetween()
    {
        return ReadBreak(CssValueKeyword.Column, CssValueKeyword.Auto, CssValueKeyword.Avoid);
    }

    private bool ReadBreakInside()
    {
        return ReadBreak(null, CssValueKeyword.Auto, CssValueKeyword.Avoid);
    }

    // The old properties only have a part of the values. The word "always" depends on the property.
    private bool ReadBreak(CssValueKeyword? always, params ReadOnlySpan<CssValueKeyword> keywords)
    {
        var value = _values.ReadKeyword(keywords);
        if (value is null && always is not null && _values.SkipKeyword(CssValueKeyword.Always))
        {
            value = CssKeywordValue.Create(always.Value);
        }

        if (value is null)
        {
            return false;
        }

        Add(CssProperties.GetLonghands(_shorthand)[0], value);
        return true;
    }

    // Reads "name / type".
    private bool ReadContainer()
    {
        if (_values.ReadLonghand(CssPropertyId.ContainerName) is not { } name)
        {
            return false;
        }

        CssValue? type = Normal;
        if (_values.SkipSlash())
        {
            type = _values.ReadLonghand(CssPropertyId.ContainerType);
            if (type is null)
            {
                return false;
            }
        }

        Add(CssPropertyId.ContainerName, name);
        Add(CssPropertyId.ContainerType, type);
        return true;
    }

    // A single value for all properties
    private bool ReadSameValue()
    {
        if (_values.ReadLonghand(CssProperties.GetLonghands(_shorthand)[0]) is not { } value)
        {
            return false;
        }

        AddAll(_shorthand, value);
        return true;
    }

    // Two values for the start and the end, in each direction. A single one applies to both.
    private bool ReadRepeatedPair()
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        if (_values.ReadLonghand(properties[0]) is not { } start)
        {
            return false;
        }

        var end = _values.ReadLonghand(properties[1]) ?? start;
        for (var i = 0; i < properties.Length; i++)
        {
            var value = i % 2 == 0
                ? start
                : end;
            Add(properties[i], value);
        }

        return true;
    }

    // Reads "200px 3 / 100px" with the width and the number of the columns in any order, followed
    // by their height.
    private bool ReadColumns()
    {
        const int MaximumPartCount = 2;
        CssValue? width = null;
        CssValue? count = null;
        var partCount = 0;
        while (partCount < MaximumPartCount && ReadNext())
        {
            partCount++;
        }

        if (partCount == 0)
        {
            return false;
        }

        CssValue? height = Automatic;
        if (_values.SkipSlash())
        {
            height = _values.ReadLonghand(CssPropertyId.ColumnHeight);
            if (height is null)
            {
                return false;
            }
        }

        Add(CssPropertyId.ColumnWidth, width ?? Automatic);
        Add(CssPropertyId.ColumnCount, count ?? Automatic);
        Add(CssPropertyId.ColumnHeight, height);
        Add(CssPropertyId.ColumnWrap, Automatic);
        return true;

        bool ReadNext()
        {
            if (_values.SkipKeyword(CssValueKeyword.Auto))
            {
                return true;
            }

            if (width is null)
            {
                width = _values.ReadLonghand(CssPropertyId.ColumnWidth);
                if (width is not null)
                {
                    return true;
                }
            }

            if (count is not null)
            {
                return false;
            }

            count = _values.ReadLonghand(CssPropertyId.ColumnCount);
            return count is not null;
        }
    }

    // Reads "10px 20px path('…') 30% auto / center". The distance and the angle are only possible
    // after a path.
    private bool ReadOffset()
    {
        var position = _values.ReadLonghand(CssPropertyId.OffsetPosition);
        var path = _values.ReadLonghand(CssPropertyId.OffsetPath);
        CssValue? distance = null;
        CssValue? angle = null;
        if (path is not null)
        {
            distance = _values.ReadLonghand(CssPropertyId.OffsetDistance);
            angle = _values.ReadLonghand(CssPropertyId.OffsetRotate);
            distance ??= _values.ReadLonghand(CssPropertyId.OffsetDistance);
        }

        CssValue? anchor = Automatic;
        if (_values.SkipSlash())
        {
            anchor = _values.ReadLonghand(CssPropertyId.OffsetAnchor);
        }

        if (anchor is null || (position is null && path is null))
        {
            return false;
        }

        Add(CssPropertyId.OffsetPosition, position ?? Normal);
        Add(CssPropertyId.OffsetPath, path ?? None);
        Add(CssPropertyId.OffsetDistance, distance ?? CssNumericValue.Create(0, CssUnit.Pixel));
        Add(CssPropertyId.OffsetRotate, angle ?? Automatic);
        Add(CssPropertyId.OffsetAnchor, anchor);
        return true;
    }

    // The order is optional, but the fallbacks are not.
    private bool ReadPositionTry()
    {
        var order = _values.ReadLonghand(CssPropertyId.PositionTryOrder) ?? CssInitialValues.GetValue(CssPropertyId.PositionTryOrder);
        if (_values.ReadLonghand(CssPropertyId.PositionTryFallbacks) is not { } fallbacks)
        {
            return false;
        }

        Add(CssPropertyId.PositionTryOrder, order);
        Add(CssPropertyId.PositionTryFallbacks, fallbacks);
        return true;
    }

    // Which space above and below the letters disappears.
    private bool ReadTextBox()
    {
        if (_values.SkipKeyword(CssValueKeyword.Normal))
        {
            Add(CssPropertyId.TextBoxTrim, None);
            Add(CssPropertyId.TextBoxEdge, Automatic);
            return true;
        }

        var trim = _values.ReadLonghand(CssPropertyId.TextBoxTrim);
        var edge = _values.ReadLonghand(CssPropertyId.TextBoxEdge);
        trim ??= _values.ReadLonghand(CssPropertyId.TextBoxTrim);
        if (trim is null && edge is null)
        {
            return false;
        }

        Add(CssPropertyId.TextBoxTrim, trim ?? CssKeywordValue.Create(CssValueKeyword.TrimBoth));
        Add(CssPropertyId.TextBoxEdge, edge ?? Automatic);
        return true;
    }

    private bool ReadBackgroundPosition()
    {
        return ReadLayerPositions(CssPropertyId.BackgroundPositionX, CssPropertyId.BackgroundPositionY, true);
    }

    private bool ReadLayerPositions(CssPropertyId horizontalProperty, CssPropertyId verticalProperty, bool allowsThreeValues)
    {
        var horizontal = ImmutableArray.CreateBuilder<CssValue>();
        var vertical = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (_values.ReadPosition(true, allowsThreeValues) is not { } position)
            {
                return false;
            }

            horizontal.Add(position.First);
            vertical.Add(position.Second);
        }
        while (_values.SkipComma());

        Add(horizontalProperty, CreateLayerValue(horizontal));
        Add(verticalProperty, CreateLayerValue(vertical));
        return true;
    }

    // A single value does not need a list.
    private static CssValue CreateLayerValue(ImmutableArray<CssValue>.Builder values)
    {
        return values.Count == 1
            ? values[0]
            : new CssListValue(CssListSeparator.Comma, values.DrainToImmutable());
    }
}
