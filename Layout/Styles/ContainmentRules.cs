// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Styles;

// The meaning of the properties "contain", "container-type" and "content-visibility"
internal static class ContainmentRules
{
    // The result does not consider that some of this only works for boxes of a certain kind.
    public static Containment Find(ComputedStyle style)
    {
        var rare = style.Rare;
        var containment = FindInWords(rare.Contain) | FindInTypes(rare.ContainerType);
        switch (rare.ContentVisibility)
        {
            case CssValueKeyword.Visible:
                break;
            case CssValueKeyword.Auto:
                containment |= Containment.Content;
                break;
            case CssValueKeyword.Hidden:
                containment |= Containment.Strict;
                break;
        }

        return containment;
    }

    // Whether conditions in style sheets can relate to the size of the element.
    public static bool IsSizeContainer(ComputedStyle style)
    {
        return (FindInTypes(style.Rare.ContainerType) & Containment.Size) != Containment.None;
    }

    private static Containment FindInWords(CssValue value)
    {
        if (value is CssListValue list)
        {
            var containment = Containment.None;
            foreach (var item in list.Values)
            {
                containment |= FindInWords(item);
            }

            return containment;
        }

        return value is CssKeywordValue keyword
            ? FindInWord(keyword.Keyword)
            : Containment.None;
    }

    private static Containment FindInWord(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Strict => Containment.Strict,
            CssValueKeyword.Content => Containment.Content,
            CssValueKeyword.Size => Containment.Size,
            CssValueKeyword.InlineSize => Containment.InlineSize,
            CssValueKeyword.Layout => Containment.Layout,
            CssValueKeyword.Paint => Containment.Paint,
            CssValueKeyword.Style => Containment.Style,
            _ => Containment.None,
        };
    }

    private static Containment FindInTypes(CssValue value)
    {
        if (value is CssListValue list)
        {
            var containment = Containment.None;
            foreach (var item in list.Values)
            {
                containment |= FindInTypes(item);
            }

            return containment;
        }

        return value is CssKeywordValue keyword
            ? FindInType(keyword.Keyword)
            : Containment.None;
    }

    private static Containment FindInType(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Size => Containment.Style | Containment.Size,
            CssValueKeyword.InlineSize => Containment.Style | Containment.InlineSize,
            CssValueKeyword.Anchored => Containment.Style,
            _ => Containment.None,
        };
    }
}
