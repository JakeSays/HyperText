// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Styles;

// The property "will-change". An element already has the side effects of the properties in its
// list, even before they get another value.
internal static class WillChange
{
    public static bool ContainsTransform(ComputedStyle style)
    {
        return Contains(style, static property => property is
            CssPropertyId.Transform or
            CssPropertyId.Perspective or
            CssPropertyId.TransformStyle or
            CssPropertyId.Translate or
            CssPropertyId.Scale or
            CssPropertyId.Rotate or
            CssPropertyId.OffsetPath or
            CssPropertyId.OffsetPosition);
    }

    public static bool ContainsFilter(ComputedStyle style)
    {
        return Contains(style, static property => property is CssPropertyId.Filter or CssPropertyId.BackdropFilter);
    }

    // Whether the element is a group for the colors behind it, which is also possible for an inline
    // element.
    public static bool CreatesGroup(ComputedStyle style)
    {
        return Contains(style, static property => property is CssPropertyId.Opacity or CssPropertyId.Filter or CssPropertyId.BackdropFilter);
    }

    // Whether the property "backdrop-filter" of a descendant only relates to what is in this
    // element.
    public static bool LimitsBackdrops(ComputedStyle style)
    {
        return Contains(style, static property => property is
            CssPropertyId.Opacity or
            CssPropertyId.Filter or
            CssPropertyId.BackdropFilter or
            CssPropertyId.MixBlendMode or
            CssPropertyId.ClipPath or
            CssPropertyId.MaskImage or
            CssPropertyId.WebkitMaskBoxImageSource);
    }

    public static bool ContainsPosition(ComputedStyle style)
    {
        return Contains(style, static property => property is CssPropertyId.Position);
    }

    public static bool ContainsContainment(ComputedStyle style)
    {
        return Contains(style, static property => property is CssPropertyId.Contain);
    }

    // The property "z-index" does not have an effect on every element.
    public static bool CreatesStackingContext(ComputedStyle style, bool allowsIndex)
    {
        // Every box in a drawing comes here, so the conditions must not create any objects.
        return Contains(style, static property => property is
            CssPropertyId.Opacity or
            CssPropertyId.Transform or
            CssPropertyId.TransformStyle or
            CssPropertyId.Perspective or
            CssPropertyId.Translate or
            CssPropertyId.Rotate or
            CssPropertyId.Scale or
            CssPropertyId.OffsetPath or
            CssPropertyId.OffsetPosition or
            CssPropertyId.MaskImage or
            CssPropertyId.WebkitMaskBoxImageSource or
            CssPropertyId.ClipPath or
            CssPropertyId.WebkitBoxReflect or
            CssPropertyId.Filter or
            CssPropertyId.BackdropFilter or
            CssPropertyId.Position or
            CssPropertyId.MixBlendMode or
            CssPropertyId.Isolation or
            CssPropertyId.Contain or
            CssPropertyId.ViewTransitionName)
            || (allowsIndex && Contains(style, static property => property is CssPropertyId.ZIndex));
    }

    private static bool Contains(ComputedStyle style, Func<CssPropertyId, bool> isMatch)
    {
        if (style.Effect.WillChange is not CssListValue list)
        {
            return false;
        }

        foreach (var item in list.Values)
        {
            if (item is CssIdentifierValue identifier && Contains(identifier.Name, isMatch))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Contains(string name, Func<CssPropertyId, bool> isMatch)
    {
        if (CssDeclarationParser.FindProperty(name) is not { } property)
        {
            return false;
        }

        if (!CssProperties.IsShorthand(property))
        {
            return isMatch(property);
        }

        foreach (var longhand in CssProperties.GetLonghands(property))
        {
            if (isMatch(longhand))
            {
                return true;
            }
        }

        return false;
    }
}
