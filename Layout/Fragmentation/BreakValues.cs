// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Fragmentation;

// The meaning of the properties "break-before", "break-after", "break-inside" and "page"
internal static class BreakValues
{
    // Between two boxes, the more specific value wins, and among equal ones that of the second box.
    public static CssValueKeyword Join(CssValueKeyword first, CssValueKeyword second)
    {
        return GetPrecedence(second) >= GetPrecedence(first)
            ? second
            : first;
    }

    public static bool IsForced(FragmentainerSpace? space, CssValueKeyword value)
    {
        return value switch
        {
            CssValueKeyword.Column => space is { Kind: FragmentainerKind.Column }
                && !space.Traits.HasFlag(FragmentainerTraits.IgnoresForcedBreaks),
            CssValueKeyword.Page or
            CssValueKeyword.Left or
            CssValueKeyword.Right or
            CssValueKeyword.Recto or
            CssValueKeyword.Verso => space is { Kind: FragmentainerKind.Page },
            _ => false,
        };
    }

    public static bool IsAvoided(FragmentainerSpace? space, CssValueKeyword value)
    {
        return value switch
        {
            CssValueKeyword.Avoid => space is not null,
            CssValueKeyword.AvoidColumn => space is { Kind: FragmentainerKind.Column },
            CssValueKeyword.AvoidPage => space is { Kind: FragmentainerKind.Page },
            _ => false,
        };
    }

    // The name of the page that a box belongs to, or null if the style does not define one.
    public static string? FindPageName(ComputedStyle style)
    {
        return style.Column.Page is CssIdentifierValue identifier
            ? identifier.Name
            : null;
    }

    private static int GetPrecedence(CssValueKeyword value)
    {
        return value switch
        {
            CssValueKeyword.Auto => 0,
            CssValueKeyword.AvoidColumn => 1,
            CssValueKeyword.AvoidPage => 2,
            CssValueKeyword.Avoid => 3,
            CssValueKeyword.Column => 4,
            CssValueKeyword.Page => 5,
            CssValueKeyword.Left or CssValueKeyword.Right or CssValueKeyword.Recto or CssValueKeyword.Verso => 6,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The value is not defined."),
        };
    }
}
