// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Css.Values;

namespace Std.Html.Css.Properties;

// Images in the place of borders.
internal sealed partial class CssShorthandReader
{
    private bool ReadBorderImage()
    {
        return ReadBorderImage(false, CssInitialValues.GetValue);
    }

    // The old property for masks always covers the middle of the box.
    private bool ReadMaskBoxImage()
    {
        return ReadBorderImage(true, _ => Initial);
    }

    // Reads the source, the repetition, and the numbers "slice / width / outset" in any order.
    private bool ReadBorderImage(bool isAlwaysFilled, Func<CssPropertyId, CssValue> selectDefault)
    {
        CssValue? source = null;
        CssValue? slice = null;
        CssValue? width = null;
        CssValue? outset = null;
        CssValue? repeat = null;
        bool hasNew;
        do
        {
            hasNew = false;
            Read(ref source, () => _values.ReadImageOrNone(), ref hasNew);
            Read(ref repeat, _values.ReadBorderImageRepeat, ref hasNew);
            if (slice is not null)
            {
                continue;
            }

            Read(ref slice, () => _values.ReadBorderImageSlice(isAlwaysFilled), ref hasNew);
            if (slice is null || !_values.SkipSlash())
            {
                continue;
            }

            // The width can be missing, but not the last value.
            width = _values.ReadBorderImageWidth();
            if (_values.SkipSlash())
            {
                outset = _values.ReadBorderImageOutset();
                if (outset is null)
                {
                    return false;
                }
            }
            else if (width is null)
            {
                return false;
            }
        }
        while (hasNew);

        if (source is null && repeat is null && slice is null)
        {
            return false;
        }

        ReadOnlySpan<CssValue?> values = [source, slice, width, outset, repeat];
        var properties = CssProperties.GetLonghands(_shorthand);
        for (var i = 0; i < values.Length; i++)
        {
            Add(properties[i], values[i] ?? selectDefault(properties[i]));
        }

        return true;
    }
}
