// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Styles;

// Finds out which marks and annotations a style puts beside the characters of a text, and on which
// side of them.
internal static class EmphasisMarks
{
    extension(ComputedStyle style)
    {
        public bool HasEmphasisMarks => style.Text.TextEmphasisStyle is not CssKeywordValue { Keyword: CssValueKeyword.None };

        // Whether ruby annotations are below the text, and not above it.
        public bool HasRubyBelow => style.Text.RubyPosition is CssKeywordValue { Keyword: CssValueKeyword.Under };

        // Whether ruby annotations only hang over spaces beside their column, and not over letters.
        public bool LimitsRubyOverhang => style.Text.RubyOverhang is CssKeywordValue { Keyword: CssValueKeyword.Spaces };

        // The sign for the marks, or null if the style does not have any
        public string? EmphasisSign => style.HasEmphasisMarks
            ? FindSign(style)
            : null;

        // Whether the marks are below the characters. In vertical lines, this is the side where the
        // lower parts of turned letters are.
        public bool HasEmphasisBelow
        {
            get
            {
                var position = style.Text.TextEmphasisPosition;
                switch (style.Text.WritingMode)
                {
                    case CssValueKeyword.HorizontalTb:
                        return HasKeyword(position, CssValueKeyword.Under);
                    case CssValueKeyword.VerticalRl:
                    case CssValueKeyword.VerticalLr:
                    case CssValueKeyword.SidewaysRl:
                        return HasKeyword(position, CssValueKeyword.Left);
                    case CssValueKeyword.SidewaysLr:
                        return !HasKeyword(position, CssValueKeyword.Left);
                    default:
                        throw new InvalidOperationException("The value of the property \"writing-mode\" is not defined.");
                }
            }
        }
    }

    // The value consists of the word "open" and the name of a shape, and one of them can be
    // missing.
    private static string FindSign(ComputedStyle style)
    {
        var value = style.Text.TextEmphasisStyle;
        if (value is CssStringValue text)
        {
            return text.Text;
        }

        var isOpen = HasKeyword(value, CssValueKeyword.Open);
        var isVertical = style.Text.WritingMode is CssValueKeyword.VerticalRl or CssValueKeyword.VerticalLr;
        return FindShape(value, isVertical) switch
        {
            CssValueKeyword.Dot => Select(isOpen, "\u25E6", "\u2022"),
            CssValueKeyword.Circle => Select(isOpen, "\u25CB", "\u25CF"),
            CssValueKeyword.DoubleCircle => Select(isOpen, "\u25CE", "\u25C9"),
            CssValueKeyword.Triangle => Select(isOpen, "\u25B3", "\u25B2"),
            CssValueKeyword.Sesame => Select(isOpen, "\uFE46", "\uFE45"),
            _ => throw new InvalidOperationException("The value of the property \"text-emphasis-style\" is not defined."),
        };
    }

    private static CssValueKeyword FindShape(CssValue value, bool isVertical)
    {
        CssValueKeyword[] shapes =
        [
            CssValueKeyword.Dot,
            CssValueKeyword.Circle,
            CssValueKeyword.DoubleCircle,
            CssValueKeyword.Triangle,
            CssValueKeyword.Sesame,
        ];
        foreach (var shape in shapes)
        {
            if (HasKeyword(value, shape))
            {
                return shape;
            }
        }

        return isVertical
            ? CssValueKeyword.Sesame
            : CssValueKeyword.Dot;
    }

    private static string Select(bool isOpen, string open, string filled)
    {
        return isOpen
            ? open
            : filled;
    }

    private static bool HasKeyword(CssValue value, CssValueKeyword keyword)
    {
        if (value is not CssListValue list)
        {
            return value is CssKeywordValue single && single.Keyword == keyword;
        }

        foreach (var item in list.Values)
        {
            if (HasKeyword(item, keyword))
            {
                return true;
            }
        }

        return false;
    }
}
