// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Boxes;

// Draws the straight sides of a border. Where two sides meet, the end of a side can be slanted.
internal static class BorderLines
{
    // The two widths are those of the neighbors if the ends of the side have to be slanted, or else zero. They are negative if
    // the slant goes in the other direction.
    public static void Draw(
        DisplayListBuilder list,
        int left,
        int top,
        int right,
        int bottom,
        BoxSide side,
        PaintColor color,
        CssValueKeyword lineStyle,
        int startWidth = 0,
        int endWidth = 0)
    {
        var isHorizontal = side is BoxSide.Top or BoxSide.Bottom;
        var thickness = isHorizontal
            ? bottom - top
            : right - left;
        var length = isHorizontal
            ? right - left
            : bottom - top;
        if (length <= 0 || thickness <= 0)
        {
            return;
        }

        switch (BorderEdge.SimplifyStyle(lineStyle, thickness))
        {
            case CssValueKeyword.Dotted:
                DrawDashes(list, left, top, right, bottom, isHorizontal, color, thickness, true);
                break;
            case CssValueKeyword.Dashed:
                DrawDashes(list, left, top, right, bottom, isHorizontal, color, thickness, false);
                break;
            case CssValueKeyword.Double:
                DrawDouble(list, left, top, right, bottom, side, color, thickness, startWidth, endWidth);
                break;
            case CssValueKeyword.Ridge:
                DrawRidge(list, left, top, right, bottom, side, color, CssValueKeyword.Outset, CssValueKeyword.Inset, startWidth, endWidth);
                break;
            case CssValueKeyword.Groove:
                DrawRidge(list, left, top, right, bottom, side, color, CssValueKeyword.Inset, CssValueKeyword.Outset, startWidth, endWidth);
                break;
            case CssValueKeyword.Inset:
                DrawSolid(list, left, top, right, bottom, side, Shade(color, IsDark(side, CssValueKeyword.Inset)), startWidth, endWidth);
                break;
            case CssValueKeyword.Outset:
                DrawSolid(list, left, top, right, bottom, side, Shade(color, IsDark(side, CssValueKeyword.Outset)), startWidth, endWidth);
                break;
            case CssValueKeyword.Solid:
                DrawSolid(list, left, top, right, bottom, side, color, startWidth, endWidth);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(lineStyle), lineStyle, "The border style is not defined.");
        }
    }

    // Whether the side is in the shadow. The light comes from the top left.
    public static bool IsDark(BoxSide side, CssValueKeyword lineStyle)
    {
        return side is BoxSide.Top or BoxSide.Left == lineStyle is CssValueKeyword.Inset;
    }

    public static PaintColor Shade(PaintColor color, bool isDark)
    {
        // The brightness of the colors (32, 32, 32) and (235, 235, 235)
        const float DarkColor = 0.014443844f;
        const float LightColor = 0.83077f;
        var luminance = color.GetLuminance();
        if (luminance <= DarkColor)
        {
            // There is nothing darker, so both sides are lighter.
            var lightColor = color.Lighten();
            return isDark
                ? lightColor
                : lightColor.Lighten();
        }

        if (isDark)
        {
            return color.Darken();
        }

        return luminance > LightColor
            ? color
            : color.Lighten();
    }

    private static void DrawSolid(
        DisplayListBuilder list,
        int left,
        int top,
        int right,
        int bottom,
        BoxSide side,
        PaintColor color,
        int startWidth,
        int endWidth)
    {
        if (startWidth == 0 && endWidth == 0)
        {
            list.Fill(new PaintRect(left, top, right, bottom), color);
            return;
        }

        var start = Math.Max(startWidth, 0);
        var end = Math.Max(endWidth, 0);
        var oppositeStart = Math.Max(-startWidth, 0);
        var oppositeEnd = Math.Max(-endWidth, 0);
        Vector2[] points = side switch
        {
            BoxSide.Top => [new(left + oppositeStart, top), new(left + start, bottom), new(right - end, bottom), new(right - oppositeEnd, top)],
            BoxSide.Bottom => [new(left + start, top), new(left + oppositeStart, bottom), new(right - oppositeEnd, bottom), new(right - end, top)],
            BoxSide.Left => [new(left, top + oppositeStart), new(left, bottom - oppositeEnd), new(right, bottom - end), new(right, top + start)],
            BoxSide.Right => [new(left, top + start), new(left, bottom - end), new(right, bottom - oppositeEnd), new(right, top + oppositeStart)],
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
        list.FillPolygon(points, color);
    }

    private static void DrawDouble(
        DisplayListBuilder list,
        int left,
        int top,
        int right,
        int bottom,
        BoxSide side,
        PaintColor color,
        int thickness,
        int startWidth,
        int endWidth)
    {
        var third = (thickness + 1) / 3;
        var isHorizontal = side is BoxSide.Top or BoxSide.Bottom;
        if (startWidth == 0 && endWidth == 0)
        {
            if (isHorizontal)
            {
                list.Fill(new PaintRect(left, top, right, top + third), color);
                list.Fill(new PaintRect(left, bottom - third, right, bottom), color);
            }
            else
            {
                list.Fill(new PaintRect(left, top, left + third, bottom), color);
                list.Fill(new PaintRect(right - third, top, right, bottom), color);
            }

            return;
        }

        var startThird = RoundAway(startWidth, 3);
        var endThird = RoundAway(endWidth, 3);
        var isFirstOutside = side is BoxSide.Top or BoxSide.Left;
        DrawLine(isFirstOutside, true);
        DrawLine(!isFirstOutside, false);

        // The outer line is as long as the box, and the inner one is shorter.
        void DrawLine(bool isOutside, bool isFirst)
        {
            var sign = isOutside
                ? -1
                : 1;
            var start = Math.Max(((sign * startWidth * 2) + 1) / 3, 0);
            var end = Math.Max(((sign * endWidth * 2) + 1) / 3, 0);
            if (isHorizontal)
            {
                var lineTop = isFirst
                    ? top
                    : bottom - third;
                Draw(list, left + start, lineTop, right - end, lineTop + third, side, color, CssValueKeyword.Solid, startThird, endThird);
            }
            else
            {
                var lineLeft = isFirst
                    ? left
                    : right - third;
                Draw(list, lineLeft, top + start, lineLeft + third, bottom - end, side, color, CssValueKeyword.Solid, startThird, endThird);
            }
        }
    }

    // Draws two lines beside each other, one with light and one in the shadow.
    private static void DrawRidge(
        DisplayListBuilder list,
        int left,
        int top,
        int right,
        int bottom,
        BoxSide side,
        PaintColor color,
        CssValueKeyword outerStyle,
        CssValueKeyword innerStyle,
        int startWidth,
        int endWidth)
    {
        var startHalf = RoundAway(startWidth, 2);
        var endHalf = RoundAway(endWidth, 2);
        var middleX = (left + right + 1) / 2;
        var middleY = (top + bottom + 1) / 2;
        switch (side)
        {
            case BoxSide.Top:
                Draw(
                    list,
                    left + (Math.Max(-startWidth, 0) / 2),
                    top,
                    right - (Math.Max(-endWidth, 0) / 2),
                    middleY,
                    side,
                    color,
                    outerStyle,
                    startHalf,
                    endHalf);
                Draw(
                    list,
                    left + (Math.Max(startWidth + 1, 0) / 2),
                    middleY,
                    right - (Math.Max(endWidth + 1, 0) / 2),
                    bottom,
                    side,
                    color,
                    innerStyle,
                    startWidth / 2,
                    endWidth / 2);
                break;
            case BoxSide.Left:
                Draw(
                    list,
                    left,
                    top + (Math.Max(-startWidth, 0) / 2),
                    middleX,
                    bottom - (Math.Max(-endWidth, 0) / 2),
                    side,
                    color,
                    outerStyle,
                    startHalf,
                    endHalf);
                Draw(
                    list,
                    middleX,
                    top + (Math.Max(startWidth + 1, 0) / 2),
                    right,
                    bottom - (Math.Max(endWidth + 1, 0) / 2),
                    side,
                    color,
                    innerStyle,
                    startWidth / 2,
                    endWidth / 2);
                break;
            case BoxSide.Bottom:
                Draw(
                    list,
                    left + (Math.Max(startWidth, 0) / 2),
                    top,
                    right - (Math.Max(endWidth, 0) / 2),
                    middleY,
                    side,
                    color,
                    innerStyle,
                    startHalf,
                    endHalf);
                Draw(
                    list,
                    left + (Math.Max(-startWidth + 1, 0) / 2),
                    middleY,
                    right - (Math.Max(-endWidth + 1, 0) / 2),
                    bottom,
                    side,
                    color,
                    outerStyle,
                    startWidth / 2,
                    endWidth / 2);
                break;
            case BoxSide.Right:
                Draw(
                    list,
                    left,
                    top + (Math.Max(startWidth, 0) / 2),
                    middleX,
                    bottom - (Math.Max(endWidth, 0) / 2),
                    side,
                    color,
                    innerStyle,
                    startHalf,
                    endHalf);
                Draw(
                    list,
                    middleX,
                    top + (Math.Max(-startWidth + 1, 0) / 2),
                    right,
                    bottom - (Math.Max(-endWidth + 1, 0) / 2),
                    side,
                    color,
                    outerStyle,
                    startWidth / 2,
                    endWidth / 2);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined.");
        }
    }

    private static void DrawDashes(
        DisplayListBuilder list,
        int left,
        int top,
        int right,
        int bottom,
        bool isHorizontal,
        PaintColor color,
        int thickness,
        bool isDotted)
    {
        var firstEdge = isHorizontal
            ? top
            : left;
        var middle = firstEdge + (thickness / 2);
        var start = isHorizontal
            ? new Vector2(left, middle)
            : new Vector2(middle, top);
        var end = isHorizontal
            ? new Vector2(right, middle)
            : new Vector2(middle, bottom);
        var direction = isHorizontal
            ? Vector2.UnitX
            : Vector2.UnitY;
        var length = isHorizontal
            ? right - left
            : bottom - top;
        var dashes = DashPattern.Create(thickness, isDotted, length, false);
        if (DashPattern.HasRoundDots(thickness, isDotted))
        {
            // The round ends go beyond the ends of the line.
            start += direction * (thickness / 2f);
            end -= direction * (thickness / 2f);
        }
        else if (isDotted)
        {
            AddDotsAtEnds(list, ref start, ref end, length, thickness, direction, color);
        }

        if (thickness % 2 != 0)
        {
            var half = new Vector2(direction.Y, direction.X) / 2;
            start += half;
            end += half;
        }

        list.DrawLine(start, end, thickness, dashes, color);
    }

    // For narrow lines, both ends need a whole dot, and the rest belongs to the gaps beside them. Skia only knows equal gaps, so
    // the dots at the ends are drawn separately.
    private static void AddDotsAtEnds(
        DisplayListBuilder list,
        ref Vector2 start,
        ref Vector2 end,
        int length,
        int width,
        Vector2 direction,
        PaintColor color)
    {
        var restOfFour = length % 4;
        var restOfSix = length % 6;
        var hasStartDot = false;
        var startGrowth = 0;
        var startOffset = 0;
        var hasEndDot = false;
        var endGrowth = 0;
        if ((width == 1 && length % 2 == 0) || (width == 3 && restOfSix == 0))
        {
            // The first dot is one pixel longer.
            hasStartDot = true;
            startGrowth = 1;
            startOffset = 1;
        }

        if ((width == 2 && restOfFour is 0 or 1) || (width == 3 && restOfSix is 1 or 2))
        {
            // The first gap is one pixel shorter.
            hasStartDot = true;
            startOffset = -1;
        }

        if ((width == 2 && restOfFour == 0) || (width == 3 && restOfSix == 1))
        {
            // The last gap is one pixel shorter.
            hasEndDot = true;
        }

        if ((width == 2 && restOfFour == 3) || (width == 3 && restOfSix is 4 or 5))
        {
            // The first gap is one pixel longer.
            hasStartDot = true;
            startOffset = 1;
        }

        if (width == 3 && restOfSix == 5)
        {
            // The last gap is one pixel longer.
            hasEndDot = true;
        }
        else if (width == 3 && restOfSix == 0)
        {
            // The last gap and the last dot are one pixel longer.
            hasEndDot = true;
            endGrowth = 1;
        }

        var across = new Vector2(direction.Y, direction.X);
        if (hasStartDot)
        {
            var corner = start - (across * (width / 2));
            var opposite = start + (across * (width - (width / 2))) + (direction * (width + startGrowth));
            list.Fill(new PaintRect(corner.X, corner.Y, opposite.X, opposite.Y), color);
            start += direction * ((2 * width) + startOffset);
        }

        if (hasEndDot)
        {
            var corner = end - (across * (width / 2)) - (direction * (width + endGrowth));
            var opposite = end + (across * (width - (width / 2)));
            list.Fill(new PaintRect(corner.X, corner.Y, opposite.X, opposite.Y), color);
            end -= direction * (width + endGrowth + 1);
        }
    }

    // Divides a number and rounds the result away from zero.
    private static int RoundAway(int width, int divisor)
    {
        var addition = width > 0
            ? 1
            : -1;
        return (width + addition) / divisor;
    }
}
