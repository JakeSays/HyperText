// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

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

    private bool ReadBorderImage(bool isAlwaysFilled, Func<CssPropertyId, CssValue> selectDefault)
    {
        if (_values.ReadBorderImage(isAlwaysFilled) is not { } image)
        {
            return false;
        }

        ReadOnlySpan<CssValue?> values = [image.Source, image.Slice, image.Width, image.Outset, image.Repeat];
        var properties = CssProperties.GetLonghands(_shorthand);
        for (var i = 0; i < values.Length; i++)
        {
            Add(properties[i], values[i] ?? selectDefault(properties[i]));
        }

        return true;
    }
}
