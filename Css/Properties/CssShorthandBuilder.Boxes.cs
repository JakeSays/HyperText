// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The images and corners of borders, columns, containers, page breaks and paths
internal sealed partial class CssShorthandBuilder
{
    // The parts are the image, the slices, the width, the outset, and the repetition.
    private CssValue BuildBorderImage(CssPropertyId shorthand)
    {
        const int WidthIndex = 2;
        const int OutsetIndex = 3;
        const int RepeatIndex = 4;
        var parts = ReadParts(shorthand);

        // The other parts only have an effect together with an image, but another rule can define
        // one.
        var isSimple = IsKeyword(parts[0], CssValueKeyword.None)
            && (!_values.OmitsInitialValues || HaveInitialValues(CssProperties.GetLonghands(shorthand)));
        return isSimple
            ? parts[0]
            : JoinWithSpaces([parts[0], JoinWithSlashes([parts[1], parts[WidthIndex], parts[OutsetIndex]]), parts[RepeatIndex]]);
    }

    // Each corner has a horizontal and a vertical radius.
    private static CssValue BuildRadius(ImmutableArray<CssValue> corners)
    {
        var horizontal = ImmutableArray.CreateBuilder<CssValue>(corners.Length);
        var vertical = ImmutableArray.CreateBuilder<CssValue>(corners.Length);
        foreach (var corner in corners)
        {
            var pair = corner as CssPairValue;
            horizontal.Add(pair?.First ?? corner);
            vertical.Add(pair?.Second ?? corner);
        }

        var horizontalSides = new CssSidesValue(horizontal.MoveToImmutable());
        var verticalSides = new CssSidesValue(vertical.MoveToImmutable());
        return CssValue.AreEqual(horizontalSides, verticalSides)
            ? horizontalSides
            : JoinWithSlashes([horizontalSides, verticalSides]);
    }

    private CssValue? BuildColumns()
    {
        // The shorthand always resets this property.
        if (!IsKeyword(Read(CssPropertyId.ColumnWrap), CssValueKeyword.Auto))
        {
            return null;
        }

        var width = Read(CssPropertyId.ColumnWidth);
        var count = Read(CssPropertyId.ColumnCount);
        var height = Read(CssPropertyId.ColumnHeight);
        CssValue columns = JoinWithSpaces([width, count]);
        if (IsKeyword(width, CssValueKeyword.Auto))
        {
            columns = count;
        }
        else if (IsKeyword(count, CssValueKeyword.Auto))
        {
            columns = width;
        }

        return IsKeyword(height, CssValueKeyword.Auto)
            ? columns
            : JoinWithSlashes([columns, height]);
    }

    private CssValue BuildContainer()
    {
        var name = Read(CssPropertyId.ContainerName);
        var type = Read(CssPropertyId.ContainerType);
        return IsKeyword(type, CssValueKeyword.Normal)
            ? name
            : JoinWithSlashes([name, type]);
    }

    private CssListValue BuildOffset()
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        var position = Read(CssPropertyId.OffsetPosition);
        var hasDistance = !_values.OmitsInitialValues || !HaveInitialValues([CssPropertyId.OffsetDistance]);
        var hasRotation = !_values.OmitsInitialValues || !HaveInitialValues([CssPropertyId.OffsetRotate]);

        // The distance and the rotation only have a meaning after a path.
        var hasPath = hasDistance || hasRotation || !HaveInitialValues([CssPropertyId.OffsetPath]);
        if (!IsKeyword(position, CssValueKeyword.Normal) || !hasPath)
        {
            values.Add(position);
        }

        if (hasPath)
        {
            values.Add(Read(CssPropertyId.OffsetPath));
        }

        if (hasDistance)
        {
            values.Add(Read(CssPropertyId.OffsetDistance));
        }

        if (hasRotation)
        {
            values.Add(Read(CssPropertyId.OffsetRotate));
        }

        var path = JoinWithSpaces(values.DrainToImmutable());
        var anchor = Read(CssPropertyId.OffsetAnchor);
        return IsKeyword(anchor, CssValueKeyword.Auto)
            ? path
            : JoinWithSlashes([path, anchor]);
    }

    private CssListValue BuildPositionTry()
    {
        var order = Read(CssPropertyId.PositionTryOrder);
        var fallbacks = Read(CssPropertyId.PositionTryFallbacks);
        return IsKeyword(order, CssValueKeyword.Normal)
            ? JoinWithSpaces([fallbacks])
            : JoinWithSpaces([order, fallbacks]);
    }

    // The old properties for breaks only know some of the values.
    private static CssValue? ConvertPageBreak(CssValue value)
    {
        return (value as CssKeywordValue)?.Keyword switch
        {
            CssValueKeyword.Page => CssKeywordValue.Create(CssValueKeyword.Always),
            CssValueKeyword.Auto or CssValueKeyword.Avoid or CssValueKeyword.Left or CssValueKeyword.Right => value,
            _ => null,
        };
    }

    private static CssValue? ConvertColumnBreak(CssValue value)
    {
        return (value as CssKeywordValue)?.Keyword switch
        {
            CssValueKeyword.Column => CssKeywordValue.Create(CssValueKeyword.Always),
            CssValueKeyword.AvoidColumn => CssKeywordValue.Create(CssValueKeyword.Avoid),
            CssValueKeyword.Auto or CssValueKeyword.Avoid => value,
            _ => null,
        };
    }

    // The old property has the word "avoid" for the keyword.
    private static CssValue? ConvertBreakInside(CssValue value, CssValueKeyword avoidKeyword)
    {
        if (IsKeyword(value, avoidKeyword))
        {
            return CssKeywordValue.Create(CssValueKeyword.Avoid);
        }

        return value is CssKeywordValue { Keyword: CssValueKeyword.Auto or CssValueKeyword.Avoid }
            ? value
            : null;
    }
}
