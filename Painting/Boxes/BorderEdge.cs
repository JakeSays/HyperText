// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// One side of a border
internal readonly struct BorderEdge
{
    // A double line needs one pixel for each line, and one for the gap.
    private const int SmallestDoubleWidth = 3;

    // The width in whole pixels
    public int Width { get; }

    public PaintColor Color { get; }

    public CssValueKeyword LineStyle { get; }

    // Whether the side belongs to this part of the box.
    public bool IsPresent { get; }

    public int UsedWidth => IsPresent
        ? Width
        : 0;

    public bool IsVisible => IsPresent && Width > 0 && HasVisibleColorAndStyle;

    public bool IsPresentButInvisible => UsedWidth > 0 && !HasVisibleColorAndStyle;

    // Whether nothing of the background is visible at the outside of the border.
    public bool ObscuresBackgroundEdge => IsPresent
        && Color.IsOpaque
        && LineStyle is not CssValueKeyword.Hidden and not CssValueKeyword.Dotted and not CssValueKeyword.Dashed;

    // Whether nothing of the background is visible behind the border.
    public bool ObscuresBackground => ObscuresBackgroundEdge && LineStyle is not CssValueKeyword.Double;

    // Whether the lines have gaps, or else they fill the whole area of the border.
    public bool HasGaps => UsedWidth > 0 && LineStyle is CssValueKeyword.Dotted or CssValueKeyword.Dashed or CssValueKeyword.Double;

    private bool HasVisibleColorAndStyle => LineStyle is not CssValueKeyword.None and not CssValueKeyword.Hidden && !Color.IsTransparent;

    public BorderEdge(int width, PaintColor color, CssValueKeyword lineStyle, bool isPresent)
    {
        Width = width;
        Color = color;
        LineStyle = SimplifyStyle(lineStyle, width);
        IsPresent = isPresent;
    }

    // The four sides in the order of the enumeration
    public static BorderEdge[] Create(ComputedStyle style, BoxSides sides)
    {
        var border = style.Border;
        return
        [
            Create(style, border.BorderTopWidth, border.BorderTopColor, border.BorderTopStyle, sides.HasFlag(BoxSides.Top)),
            Create(style, border.BorderRightWidth, border.BorderRightColor, border.BorderRightStyle, sides.HasFlag(BoxSides.Right)),
            Create(style, border.BorderBottomWidth, border.BorderBottomColor, border.BorderBottomStyle, sides.HasFlag(BoxSides.Bottom)),
            Create(style, border.BorderLeftWidth, border.BorderLeftColor, border.BorderLeftStyle, sides.HasFlag(BoxSides.Left)),
        ];
    }

    // A thin border does not have enough room for details.
    public static CssValueKeyword SimplifyStyle(CssValueKeyword lineStyle, int width)
    {
        var isSolid = (lineStyle is CssValueKeyword.Double && width < SmallestDoubleWidth)
            || (lineStyle is CssValueKeyword.Ridge or CssValueKeyword.Groove && width <= 1);
        return isSolid
            ? CssValueKeyword.Solid
            : lineStyle;
    }

    // Borders with light and dark sides do not follow the color of the text, except in tables.
    // Every "hr" depends on this.
    public static PaintColor FindColor(ComputedStyle style, StyleColor color, CssValueKeyword lineStyle)
    {
        const uint LightGray = 0xFFEEEEEE;
        var hasLight = lineStyle is CssValueKeyword.Inset or CssValueKeyword.Outset or CssValueKeyword.Ridge or CssValueKeyword.Groove;
        var isTable = style.Box.Display.IsTablePart || style.Box.Display.Inside is CssValueKeyword.Table;
        return hasLight && !isTable
            ? PaintColor.Create(color.Resolve(CssColor.CreateFromBytes(LightGray)))
            : PaintColor.Create(style.Resolve(color));
    }

    // The distance of the inner side of the outer line from the edge, or that of the outer side of
    // the inner line
    public int GetDoubleLineWidth(bool isOuter)
    {
        var width = isOuter
            ? UsedWidth / 3f
            : UsedWidth * 2f / 3f;
        return (int)MathF.Round(width, MidpointRounding.AwayFromZero);
    }

    // The same side in black, even if the border is transparent. This is a mask for a background
    // that is only visible in the place of the border.
    public BorderEdge ToMask()
    {
        return new BorderEdge(Width, PaintColor.Black, LineStyle, UsedWidth > 0);
    }

    public BorderEdge Limit(int maximumWidth)
    {
        return Width > maximumWidth
            ? new BorderEdge(maximumWidth, Color, LineStyle, IsPresent)
            : this;
    }

    private static BorderEdge Create(ComputedStyle style, float width, StyleColor color, CssValueKeyword lineStyle, bool isPresent)
    {
        var usedWidth = lineStyle is CssValueKeyword.None or CssValueKeyword.Hidden
            ? 0
            : (int)width;
        return new BorderEdge(usedWidth, FindColor(style, color, lineStyle), lineStyle, isPresent);
    }
}
