// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Ruby;

// Distributes the free space of a base text or an annotation that is narrower than its column. See
// https://drafts.csswg.org/css-ruby/#ruby-align-property.
internal static class RubyAlignment
{
    // Text at an edge of its line does not keep any space free there, see
    // https://drafts.csswg.org/css-ruby/#line-edge.
    public static RubyInsets Align(LineInfo line, LayoutUnit availableWidth, bool isAtStart, bool isAtEnd)
    {
        var space = availableWidth - line.VisibleWidth;
        if (space <= LayoutUnit.Zero)
        {
            return default;
        }

        var textAlign = line.TextAlign;
        switch (line.Style.Text.RubyAlign)
        {
            case CssValueKeyword.SpaceAround:
                // The property "text-align" still counts, because this is the default.
                break;
            case CssValueKeyword.SpaceBetween:
                isAtStart = true;
                isAtEnd = true;
                textAlign = CssValueKeyword.Justify;
                break;
            case CssValueKeyword.Start:
                return AlignToSide(space, !line.IsRightToLeft);
            case CssValueKeyword.Center:
                return Center(space);
            default:
                throw new InvalidOperationException("The value of the property \"ruby-align\" is not defined.");
        }

        switch (textAlign)
        {
            case CssValueKeyword.Justify:
                return Justify(line, space, isAtStart, isAtEnd);
            case CssValueKeyword.Start:
                return AlignToSide(space, !line.IsRightToLeft);
            case CssValueKeyword.End:
                return AlignToSide(space, line.IsRightToLeft);
            case CssValueKeyword.Left:
            case CssValueKeyword.WebkitLeft:
                return AlignToSide(space, true);
            case CssValueKeyword.Right:
            case CssValueKeyword.WebkitRight:
                return AlignToSide(space, false);
            case CssValueKeyword.Center:
            case CssValueKeyword.WebkitCenter:
                return Center(space);
            default:
                throw new InvalidOperationException("The value of the property \"text-align\" is not defined.");
        }
    }

    private static RubyInsets Justify(LineInfo line, LayoutUnit space, bool isAtStart, bool isAtEnd)
    {
        if (isAtStart && isAtEnd)
        {
            return Justification.Justify(line, space)
                ? default
                : Center(space);
        }

        if (Justification.JustifyRuby(line, space) is not { } inset)
        {
            return isAtStart || isAtEnd
                ? AlignToSide(space, isAtStart)
                : Center(space);
        }

        if (isAtStart)
        {
            return new RubyInsets(LayoutUnit.Zero, inset * 2);
        }

        return isAtEnd
            ? new RubyInsets(inset * 2, LayoutUnit.Zero)
            : new RubyInsets(inset, inset);
    }

    private static RubyInsets AlignToSide(LayoutUnit space, bool isLeft)
    {
        return isLeft
            ? new RubyInsets(LayoutUnit.Zero, space)
            : new RubyInsets(space, LayoutUnit.Zero);
    }

    private static RubyInsets Center(LayoutUnit space)
    {
        return new RubyInsets(space / 2, space / 2);
    }
}
