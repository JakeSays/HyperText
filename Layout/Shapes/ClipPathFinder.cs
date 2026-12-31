// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Shapes;

// Finds the shape of the property "clip-path". Boxes of HTML and shapes of SVG have different rules
// for it.
internal abstract class ClipPathFinder
{
    // The path of a function such as "circle()" or of a box, in the current coordinates. The result
    // is null if the property does not hide anything. The value is not a URI.
    public PaintPath? Find(CssValue value)
    {
        return value switch
        {
            CssListValue { Values: [var shape, CssKeywordValue box] } => FindShapePath(shape, box.Keyword),
            CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial } => null,
            CssKeywordValue box => FindBoxPath(box.Keyword),
            CssListValue { Values: [CssKeywordValue box] } => FindBoxPath(box.Keyword),
            CssListValue { Values: [var shape] } => FindShapePath(shape, CssValueKeyword.BorderBox),
            _ => FindShapePath(value, CssValueKeyword.BorderBox),
        };
    }

    // The outline of a box such as "padding-box"
    protected abstract PaintPath FindBoxPath(CssValueKeyword box);

    // The outline of a function such as "circle()" in such a box
    protected abstract PaintPath FindShapePath(CssValue shape, CssValueKeyword box);
}
